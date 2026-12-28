import sys
import os
import time
import json
import wave
import struct
import shutil
import tempfile
import threading
import queue
import subprocess
import argparse
import math
import tkinter as tk
from tkinter import ttk, filedialog, messagebox

import numpy as np

def run_cmd(cmd, timeout=60):
    startupinfo = None
    if os.name == 'nt':
        startupinfo = subprocess.STARTUPINFO()
        startupinfo.dwFlags |= subprocess.STARTF_USESHOWWINDOW
        startupinfo.wShowWindow = subprocess.SW_HIDE
    try:
        res = subprocess.run(
            cmd,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            startupinfo=startupinfo,
            timeout=timeout
        )
        return res.returncode, res.stdout, res.stderr
    except subprocess.TimeoutExpired:
        return -1, b'', b'Command timed out'
    except Exception as e:
        return -1, b'', str(e).encode('utf-8')

def find_ffmpeg():
    candidates = []
    meipass = getattr(sys, '_MEIPASS', None)
    if meipass:
        candidates.append(os.path.join(meipass, 'ffmpeg.exe'))
    candidates.append(os.path.join(os.path.dirname(os.path.abspath(sys.argv[0])), 'ffmpeg.exe'))
    for c in candidates:
        if os.path.exists(c):
            return c
    return shutil.which('ffmpeg')

def check_dependencies():
    missing = []
    if not find_ffmpeg():
        missing.append('ffmpeg (請執行 winget install Gyan.FFmpeg)')
    yt_ok = False
    try:
        import yt_dlp  # noqa
        yt_ok = True
    except Exception:
        if shutil.which('yt-dlp'):
            yt_ok = True
    if not yt_ok:
        missing.append('yt-dlp (請執行 pip install yt-dlp)')
    return missing

def decode_audio_to_wav(input_path, output_wav_path):
    cmd = [
        find_ffmpeg() or 'ffmpeg', '-y', '-i', input_path,
        '-ar', '22050', '-ac', '1', '-sample_fmt', 's16',
        output_wav_path
    ]
    code, out, err = run_cmd(cmd, timeout=120)
    if code != 0:
        raise RuntimeError(f"FFmpeg 轉檔失敗: {err.decode('utf-8', errors='ignore')[-300:]}")

def download_youtube_audio(url, output_dir):
    outtmpl = os.path.join(output_dir, 'audio_file.%(ext)s')
    try:
        import yt_dlp
        opts = {
            'format': 'bestaudio/best',
            'noplaylist': True,
            'outtmpl': outtmpl,
            'quiet': True,
            'no_warnings': True,
        }
        with yt_dlp.YoutubeDL(opts) as ydl:
            ydl.download([url])
    except ImportError:
        ytdlp = ['yt-dlp'] if shutil.which('yt-dlp') else [sys.executable, '-m', 'yt_dlp']
        cmd = ytdlp + ['-f', 'bestaudio', '--no-playlist', '--no-warnings',
                       '-o', outtmpl, url]
        code, out, err = run_cmd(cmd, timeout=300)
        if code != 0:
            raise RuntimeError(f"下載失敗: {err.decode('utf-8', errors='ignore')[-300:]}")
    except Exception as e:
        raise RuntimeError(f"下載失敗: {str(e)[-300:]}")
    downloaded = None
    for f in os.listdir(output_dir):
        if f.startswith('audio_file.'):
            downloaded = os.path.join(output_dir, f)
            break
    if not downloaded:
        raise RuntimeError("找不到下載的音訊檔案")
    return downloaded

def read_wav_file(path):
    with wave.open(path, 'rb') as wf:
        n_channels = wf.getnchannels()
        sampwidth = wf.getsampwidth()
        framerate = wf.getframerate()
        n_frames = wf.getnframes()
        raw_data = wf.readframes(n_frames)
    
    if sampwidth == 1:
        data = np.frombuffer(raw_data, dtype=np.uint8).astype(np.float32)
        data = (data - 128.0) / 128.0
    elif sampwidth == 2:
        data = np.frombuffer(raw_data, dtype=np.int16).astype(np.float32) / 32768.0
    elif sampwidth == 3:
        arr = np.frombuffer(raw_data, dtype=np.uint8)
        arr = arr.reshape(-1, 3)
        padded = np.pad(arr, ((0,0), (0,1)), mode='constant')
        int32_arr = padded.view(np.int32).flatten()
        data = int32_arr.astype(np.float32) / 8388608.0
    elif sampwidth == 4:
        data = np.frombuffer(raw_data, dtype=np.int32).astype(np.float32) / 2147483648.0
    else:
        raise ValueError(f"不支援的採樣寬度: {sampwidth}")
    
    if n_channels > 1:
        data = data.reshape(-1, n_channels).mean(axis=1)
        
    return data, framerate

def analyze_wav(path):
    samples, sr = read_wav_file(path)
    duration_sec = len(samples) / sr
    if duration_sec < 5.0:
        raise ValueError("音訊長度小於 5 秒，無法進行有效分析。")
    
    start_idx = int(0.10 * len(samples))
    end_idx = int(0.90 * len(samples))
    max_len = int(120 * sr)
    if (end_idx - start_idx) > max_len:
        end_idx = start_idx + max_len
    
    if end_idx - start_idx > sr * 5:
        samples_seg = samples[start_idx:end_idx]
    else:
        samples_seg = samples

    frame_length = 2048
    hop_length = 512
    window = np.hanning(frame_length)
    
    n_frames = 1 + (len(samples_seg) - frame_length) // hop_length
    if n_frames < 10:
        samples_seg = samples
        n_frames = 1 + (len(samples_seg) - frame_length) // hop_length
        if n_frames < 10:
            raise ValueError("音訊檔案過短。")

    stft_frames = np.zeros((frame_length // 2 + 1, n_frames), dtype=np.float32)
    for i in range(n_frames):
        start = i * hop_length
        frame = samples_seg[start:start + frame_length] * window
        fft_res = np.fft.rfft(frame)
        stft_frames[:, i] = np.abs(fft_res)
    
    flux = np.sum(np.maximum(0, np.diff(stft_frames, axis=1, prepend=stft_frames[:, :1])), axis=0)
    if np.max(flux) > 0:
        flux = flux / np.max(flux)
    flux = flux - np.mean(flux)

    fps = sr / hop_length
    min_bpm, max_bpm = 40.0, 200.0
    min_lag = int(60.0 * fps / max_bpm)
    max_lag = int(60.0 * fps / min_bpm)
    
    autocorr = np.correlate(flux, flux, mode='full')
    autocorr = autocorr[len(autocorr)//2:]
    
    lags = np.arange(min_lag, min(max_lag + 1, len(autocorr)))
    if len(lags) == 0:
        lags = np.arange(10, 100)
    
    scores = np.zeros_like(lags, dtype=np.float32)
    for idx, lag in enumerate(lags):
        if lag < len(autocorr):
            b = 60.0 * fps / lag
            prior = math.exp(-((math.log(b) - math.log(110.0)) ** 2) / 0.5)
            scores[idx] = autocorr[lag] * (0.7 + 0.3 * prior)
            
    if len(scores) > 0:
        best_local_idx = np.argmax(scores)
        best_lag = lags[best_local_idx]
        
        if 0 < best_local_idx < len(scores) - 1:
            y1, y2, y3 = scores[best_local_idx-1], scores[best_local_idx], scores[best_local_idx+1]
            denom = (y1 - 2*y2 + y3)
            if denom != 0:
                delta = 0.5 * (y1 - y3) / denom
                exact_lag = best_lag + delta
            else:
                exact_lag = float(best_lag)
        else:
            exact_lag = float(best_lag)
            
        est_bpm = 60.0 * fps / exact_lag
    else:
        est_bpm = 120.0
        exact_lag = 60.0 * fps / 120.0

    bpm_candidates = []
    raw_bpms = [est_bpm, est_bpm / 2.0, est_bpm * 2.0, est_bpm / 1.5, est_bpm * 1.5]
    seen = set()
    for b in raw_bpms:
        if 40 <= b <= 200:
            rb = round(b, 1)
            if rb not in seen:
                seen.add(rb)
                score_factor = 1.0 if abs(rb - est_bpm) < 1e-3 else (0.8 if 60 <= rb <= 160 else 0.5)
                bpm_candidates.append((rb, float(score_factor)))
    
    bpm_candidates.sort(key=lambda x: x[1], reverse=True)
    if not bpm_candidates:
        bpm_candidates = [(round(est_bpm, 1), 1.0)]
    
    final_bpm = bpm_candidates[0][0]
    bpm_confidence = float(min(1.0, max(0.2, bpm_candidates[0][1])))

    freqs = np.fft.rfftfreq(frame_length, 1.0 / sr)
    chroma = np.zeros((12, n_frames), dtype=np.float32)
    
    valid_bins = (freqs >= 55.0) & (freqs <= 4000.0)
    f_valid = freqs[valid_bins]
    stft_valid = stft_frames[valid_bins, :]
    
    if len(f_valid) > 0:
        midi_notes = 12 * np.log2(f_valid / 440.0 + 1e-10) + 69
        pitch_classes = np.round(midi_notes).astype(int) % 12
        for pc in range(12):
            mask = (pitch_classes == pc)
            if np.any(mask):
                chroma[pc, :] = np.sum(stft_valid[mask, :], axis=0)
    
    chroma_sum = np.sum(chroma, axis=1)
    if np.sum(chroma_sum) > 0:
        chroma_sum = chroma_sum / np.sum(chroma_sum)
    
    major_profile = np.array([6.35, 2.23, 3.48, 2.33, 4.38, 4.09, 2.52, 5.19, 2.39, 3.66, 2.29, 2.88])
    minor_profile = np.array([6.33, 2.68, 3.52, 5.38, 2.60, 3.53, 2.54, 4.75, 3.98, 2.69, 3.34, 3.17])
    
    note_names = ['C', 'C#', 'D', 'D#', 'E', 'F', 'F#', 'G', 'G#', 'A', 'A#', 'B']
    key_corrs = []
    
    for i in range(12):
        maj_rot = np.roll(major_profile, i)
        min_rot = np.roll(minor_profile, i)
        
        r_maj = np.corrcoef(chroma_sum, maj_rot)[0, 1] if np.std(chroma_sum) > 0 and np.std(maj_rot) > 0 else 0.0
        r_min = np.corrcoef(chroma_sum, min_rot)[0, 1] if np.std(chroma_sum) > 0 and np.std(min_rot) > 0 else 0.0
        
        if math.isnan(r_maj): r_maj = 0.0
        if math.isnan(r_min): r_min = 0.0
        
        key_corrs.append((f"{note_names[i]} major", float(r_maj)))
        key_corrs.append((f"{note_names[i]} minor", float(r_min)))
        
    key_corrs.sort(key=lambda x: x[1], reverse=True)
    key_candidates = key_corrs[:3]
    best_key = key_candidates[0][0]
    key_confidence = float(max(0.1, min(1.0, (key_candidates[0][1] + 1.0) / 2.0)))

    # --- Time signature: beat accent pattern ---
    beat_period_frames = exact_lag
    # find beat phase that maximizes onset strength on the beat grid
    best_phase, best_grid_sum = 0.0, -1e18
    for phase in np.linspace(0, beat_period_frames, 24, endpoint=False):
        idx = np.arange(phase, len(flux), beat_period_frames).astype(int)
        idx = idx[idx < len(flux)]
        if len(idx) > 4:
            total = float(np.sum(flux[idx]))
            if total > best_grid_sum:
                best_grid_sum, best_phase = total, phase
    grid_idx = np.arange(best_phase, len(flux), beat_period_frames).astype(int)
    grid_idx = grid_idx[grid_idx < len(flux)]
    beat_strength = np.array([
        np.mean(flux[max(0, g - 2):min(len(flux), g + 3)]) for g in grid_idx
    ], dtype=np.float64)
    # drop first/last partial beats
    if len(beat_strength) > 8:
        beat_strength = beat_strength[1:-1]

    meter_scores = {}
    if len(beat_strength) >= 12 and np.std(beat_strength) > 0:
        grand_mean = np.mean(beat_strength)
        total_ss = float(np.sum((beat_strength - grand_mean) ** 2))
        for m in (4, 3, 6, 2):
            # eta^2: fraction of accent variance explained by position in bar,
            # maximized over rotation (which position is the downbeat)
            best_eta = 0.0
            for rot in range(m):
                between_ss = 0.0
                for pos in range(m):
                    group = beat_strength[(np.arange(len(beat_strength)) + rot) % m == pos]
                    if len(group):
                        between_ss += len(group) * (np.mean(group) - grand_mean) ** 2
                eta = between_ss / total_ss if total_ss > 0 else 0.0
                # penalize extra groups so 6/2 do not win by overfitting
                eta_adj = eta - 0.03 * (m - 2)
                if eta_adj > best_eta:
                    best_eta = eta_adj
            meter_scores[m] = best_eta
        meter_scores[4] += 0.04  # mild prior: most pop music is 4/4
    else:
        meter_scores = {4: 0.5, 3: 0.3, 6: 0.2, 2: 0.1}

    ts_map = {4: "4/4", 3: "3/4", 6: "6/8", 2: "2/4"}
    sorted_meters = sorted(meter_scores.items(), key=lambda x: x[1], reverse=True)
    max_s = max(meter_scores.values()) if meter_scores else 1.0
    if max_s <= 0:
        max_s = 1.0
    ts_candidates = [(ts_map[m], float(max(0.0, min(1.0, score / max_s))))
                     for m, score in sorted_meters]
    best_ts = ts_candidates[0][0]
    # confidence: gap between best and second candidate
    gap = sorted_meters[0][1] - sorted_meters[1][1] if len(sorted_meters) > 1 else 0.0
    ts_confidence = float(max(0.2, min(0.95, 0.45 + gap * 1.5)))

    return {
        "bpm": float(round(final_bpm, 1)),
        "bpm_candidates": bpm_candidates,
        "key": best_key,
        "key_candidates": key_candidates,
        "time_signature": best_ts,
        "ts_candidates": ts_candidates,
        "duration_sec": float(round(duration_sec, 2)),
        "confidences": {
            "bpm": bpm_confidence,
            "key": key_confidence,
            "time_signature": ts_confidence
        }
    }

class SongAnalyzerApp:
    def __init__(self, root):
        self.root = root
        self.root.title("歌曲速度／Key／拍號分析")
        self.root.geometry("640x560")
        self.root.minsize(600, 520)
        
        self.default_font = ("Microsoft JhengHei", 10)
        self.bold_font = ("Microsoft JhengHei", 11, "bold")
        self.title_font = ("Microsoft JhengHei", 14, "bold")
        
        style = ttk.Style()
        style.theme_use('clam')
        style.configure('.', font=self.default_font)
        
        self.q = queue.Queue()
        self.is_running = False
        
        self.create_widgets()
        self.check_queue()
        
    def create_widgets(self):
        main_frame = ttk.Frame(self.root, padding="15")
        main_frame.pack(fill=tk.BOTH, expand=True)
        
        title_lbl = ttk.Label(main_frame, text="歌曲速度／Key／拍號分析", font=self.title_font)
        title_lbl.pack(anchor=tk.W, pady=(0, 10))
        
        input_frame = ttk.LabelFrame(main_frame, text=" 輸入音訊來源 ", padding="10")
        input_frame.pack(fill=tk.X, pady=(0, 10))
        
        link_lbl = ttk.Label(input_frame, text="YouTube 連結或本機檔案路徑：")
        link_lbl.pack(anchor=tk.W, pady=(0, 3))
        
        entry_frame = ttk.Frame(input_frame)
        entry_frame.pack(fill=tk.X, pady=(0, 3))
        
        self.url_var = tk.StringVar()
        self.url_entry = ttk.Entry(entry_frame, textvariable=self.url_var, font=self.default_font)
        self.url_entry.pack(side=tk.LEFT, fill=tk.X, expand=True, padx=(0, 5))
        
        self.file_btn = ttk.Button(entry_frame, text="選擇音訊檔案…", command=self.choose_file)
        self.file_btn.pack(side=tk.RIGHT)
        
        hint_lbl = ttk.Label(input_frame, text="提示：貼上 YouTube 連結，或按右邊按鈕選取本機檔案 (mp3, wav, m4a, flac, ogg, webm)", foreground="#666666", font=("Microsoft JhengHei", 9))
        hint_lbl.pack(anchor=tk.W)
        
        btn_frame = ttk.Frame(main_frame)
        btn_frame.pack(fill=tk.X, pady=(0, 10))
        
        self.analyze_btn = tk.Button(
            btn_frame, text="開始分析", font=self.bold_font,
            bg="#2b579a", fg="white", activebackground="#1e3f70", activeforeground="white",
            relief=tk.FLAT, padx=20, pady=6, command=self.start_analysis
        )
        self.analyze_btn.pack(side=tk.LEFT, padx=(0, 10))
        
        self.clear_btn = ttk.Button(btn_frame, text="清除", command=self.clear_all)
        self.clear_btn.pack(side=tk.LEFT)
        
        self.status_var = tk.StringVar(value="就緒")
        status_lbl = ttk.Label(main_frame, textvariable=self.status_var, font=("Microsoft JhengHei", 10, "bold"), foreground="#0066cc")
        status_lbl.pack(anchor=tk.W, pady=(0, 10))
        
        result_frame = ttk.LabelFrame(main_frame, text=" 分析結果 ", padding="10")
        result_frame.pack(fill=tk.BOTH, expand=True, pady=(0, 10))
        result_frame.columnconfigure(0, weight=1)
        result_frame.columnconfigure(1, weight=1)
        result_frame.columnconfigure(2, weight=1)
        result_frame.rowconfigure(0, weight=1)
        
        self.bpm_card = self.create_result_card(result_frame, "速度 BPM", 0)
        self.key_card = self.create_result_card(result_frame, "調性 (Key)", 1)
        self.ts_card = self.create_result_card(result_frame, "拍號 (Time Sig)", 2)
        
        note_text = "註：結果為演算法估計，Key 可能與關係大小調混淆、速度可能差一倍、拍號以 3/4 與 4/4 區分為主，請再用耳朵確認。"
        note_lbl = ttk.Label(main_frame, text=note_text, foreground="#666666", font=("Microsoft JhengHei", 9), wraplength=580)
        note_lbl.pack(anchor=tk.W)

    def create_result_card(self, parent, title, col):
        frame = ttk.Frame(parent, relief=tk.SOLID, borderwidth=1, padding=8)
        frame.grid(row=0, column=col, sticky="nsew", padx=4)
        
        t_lbl = ttk.Label(frame, text=title, font=self.bold_font, foreground="#333333")
        t_lbl.pack(anchor=tk.W, pady=(0, 5))
        
        main_val_lbl = ttk.Label(frame, text="--", font=("Microsoft JhengHei", 18, "bold"), foreground="#005a9e")
        main_val_lbl.pack(anchor=tk.W, pady=(0, 5))
        
        sub_lbl = ttk.Label(frame, text="候選：\n--\n--", font=("Microsoft JhengHei", 9), foreground="#555555")
        sub_lbl.pack(anchor=tk.W)
        
        return {"main": main_val_lbl, "sub": sub_lbl}

    def choose_file(self):
        fpath = filedialog.askopenfilename(
            title="選擇音訊檔案",
            filetypes=[
                ("音訊檔案", "*.mp3 *.wav *.m4a *.flac *.ogg *.webm *.aac"),
                ("所有檔案", "*.*")
            ]
        )
        if fpath:
            self.url_var.set(fpath)

    def clear_all(self):
        self.url_var.set("")
        self.status_var.set("就緒")
        self.bpm_card["main"].config(text="--")
        self.bpm_card["sub"].config(text="候選：\n--\n--")
        self.key_card["main"].config(text="--")
        self.key_card["sub"].config(text="候選：\n--\n--")
        self.ts_card["main"].config(text="--")
        self.ts_card["sub"].config(text="候選：\n--\n--")

    def set_running(self, running):
        self.is_running = running
        if running:
            self.analyze_btn.config(state=tk.DISABLED, bg="#cccccc")
            self.file_btn.config(state=tk.DISABLED)
        else:
            self.analyze_btn.config(state=tk.NORMAL, bg="#2b579a")
            self.file_btn.config(state=tk.NORMAL)

    def start_analysis(self):
        if self.is_running:
            return
        
        source = self.url_var.get().strip()
        if not source:
            messagebox.showwarning("警告", "請先輸入 YouTube 連結或選擇本機音訊檔案。")
            return
        
        missing = check_dependencies()
        if missing:
            msg = "缺少必要外部工具:\n" + "\n".join(missing) + "\n\n請安裝後再重試。"
            messagebox.showerror("缺少相依套件", msg)
            return
        
        self.set_running(True)
        self.status_var.set("準備中...")
        
        threading.Thread(target=self.worker_thread, args=(source,), daemon=True).start()

    def worker_thread(self, source):
        temp_dir = tempfile.mkdtemp()
        wav_path = None
        try:
            if source.startswith("http://") or source.startswith("https://") or "youtube.com" in source or "youtu.be" in source:
                self.q.put(("status", "下載中… (yt-dlp)"))
                downloaded_file = download_youtube_audio(source, temp_dir)
                self.q.put(("status", "轉檔中… (ffmpeg)"))
                wav_path = os.path.join(temp_dir, "decoded.wav")
                decode_audio_to_wav(downloaded_file, wav_path)
            else:
                if not os.path.exists(source):
                    raise FileNotFoundError(f"找不到檔案: {source}")
                self.q.put(("status", "轉檔中… (ffmpeg)"))
                wav_path = os.path.join(temp_dir, "decoded.wav")
                decode_audio_to_wav(source, wav_path)
            
            self.q.put(("status", "分析中… (numpy)"))
            result = analyze_wav(wav_path)
            self.q.put(("result", result))
        except Exception as e:
            self.q.put(("error", str(e)))
        finally:
            try:
                shutil.rmtree(temp_dir, ignore_errors=True)
            except:
                pass

    def check_queue(self):
        try:
            while True:
                msg_type, data = self.q.get_nowait()
                if msg_type == "status":
                    self.status_var.set(data)
                elif msg_type == "result":
                    self.status_var.set("完成")
                    self.display_result(data)
                    self.set_running(False)
                elif msg_type == "error":
                    self.status_var.set("錯誤")
                    self.set_running(False)
                    messagebox.showerror("分析錯誤", data)
        except queue.Empty:
            pass
        self.root.after(100, self.check_queue)

    def display_result(self, res):
        bpm = res["bpm"]
        bpm_cands = res["bpm_candidates"]
        bpm_str = f"{bpm}"
        bpm_sub_lines = ["候選："]
        for b, score in bpm_cands[1:3]:
            bpm_sub_lines.append(f"• {b} BPM")
        if len(bpm_sub_lines) == 1:
            bpm_sub_lines.append("• 無其他主要候選")
        self.bpm_card["main"].config(text=f"{bpm} BPM")
        self.bpm_card["sub"].config(text="\n".join(bpm_sub_lines))
        
        key = res["key"]
        key_cands = res["key_candidates"]
        key_sub_lines = ["候選："]
        for k, corr in key_cands[1:3]:
            key_sub_lines.append(f"• {k}")
        self.key_card["main"].config(text=key)
        self.key_card["sub"].config(text="\n".join(key_sub_lines))
        
        ts = res["time_signature"]
        ts_cands = res["ts_candidates"]
        ts_sub_lines = ["候選："]
        for t, sc in ts_cands[1:3]:
            ts_sub_lines.append(f"• {t}")
        if len(ts_sub_lines) == 1:
            ts_sub_lines.append("• 無")
        self.ts_card["main"].config(text=ts)
        self.ts_card["sub"].config(text="\n".join(ts_sub_lines))

def main():
    parser = argparse.ArgumentParser(description="歌曲速度／Key／拍號分析")
    parser.add_argument("--cli", type=str, help="CLI 模式：指定要分析的音訊檔案路徑")
    args = parser.parse_args()
    
    if args.cli:
        fpath = args.cli
        if not os.path.exists(fpath):
            print(json.dumps({"error": f"File not found: {fpath}"}, ensure_ascii=False))
            sys.exit(1)
        try:
            temp_dir = tempfile.mkdtemp()
            wav_path = os.path.join(temp_dir, "cli_decoded.wav")
            decode_audio_to_wav(fpath, wav_path)
            res = analyze_wav(wav_path)
            print(json.dumps(res, ensure_ascii=False, indent=2))
        except Exception as e:
            print(json.dumps({"error": str(e)}, ensure_ascii=False))
            sys.exit(1)
        finally:
            try:
                shutil.rmtree(temp_dir, ignore_errors=True)
            except:
                pass
        sys.exit(0)
    else:
        root = tk.Tk()
        app = SongAnalyzerApp(root)
        root.mainloop()

if __name__ == '__main__':
    main()
