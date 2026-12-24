using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using UnityEngine;

namespace SpUtilities.Tools
{
    internal sealed class MediaBridge : MonoBehaviour
    {
        private const string HelperFileName = "SpankyVRCMedia.exe";
        private const string HelperUrl = "https://github.com/Spankypluh/SpUtilities/releases/download/media-helper/SpankyVRCMedia.exe";

        internal sealed class Session
        {
            public string Id;
            public string Title;
            public string Artist;
            public double StartTime;
            public double EndTime;
            public double Position;
            public string PlaybackStatus;
            public string Thumbnail;
        }

        public static MediaBridge Instance { get; private set; }

        public event Action OnMediaChanged;

        private readonly Queue<Action> _mainThreadQueue = [];
        private readonly Dictionary<string, Session> _sessions = [];

        private Process _process;
        private string _focusId;
        private bool _startRequested;

        public void EnsureStarted()
        {
            if (_startRequested) return;
            _startRequested = true;

            string helperPath = FindHelper();
            if (helperPath == null)
            {
                _ = DownloadHelper();
                return;
            }

            StartHelper(helperPath);
        }

        private async Task DownloadHelper()
        {
            string target = Path.Combine(Path.GetDirectoryName(Application.dataPath), HelperFileName);
            string temp = target + ".tmp";

            try
            {
                using (HttpClient client = new HttpClient())
                using (Stream stream = await client.GetStreamAsync(HelperUrl))
                using (FileStream fileStream = new FileStream(temp, FileMode.Create))
                {
                    await stream.CopyToAsync(fileStream);
                }

                if (File.Exists(target)) File.Delete(target);
                File.Move(temp, target);
                Logging.Info($"Media helper downloaded: {target}");
            }
            catch (Exception ex)
            {
                Logging.Warning($"Media helper download failed: {ex.Message}");
                return;
            }

            string downloaded = FindHelper();
            if (downloaded != null)
                StartHelper(downloaded);
        }

        private void StartHelper(string helperPath)
        {
            try
            {
                _process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = helperPath,
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    },
                    EnableRaisingEvents = true
                };

                _process.OutputDataReceived += (sender, args) =>
                {
                    if (string.IsNullOrEmpty(args.Data)) return;
                    OnDataReceived(args.Data);
                };

                _process.Exited += (sender, args) => Logging.Warning("Media helper exited.");

                _process.Start();
                _process.BeginOutputReadLine();
                Logging.Info($"Media helper started: {helperPath}");
            }
            catch (Exception ex)
            {
                Logging.Warning($"Media helper failed to start: {ex.Message}");
                _process?.Dispose();
                _process = null;
            }
        }

        public Session GetFocusedSession()
        {
            if (!string.IsNullOrEmpty(_focusId) && _sessions.TryGetValue(_focusId, out Session session))
                return session;
            return null;
        }

        public void SendCommand(string command)
        {
            Dictionary<string, object> payload = new Dictionary<string, object> { ["Command"] = command };
            SendPayload(payload);
        }

        public void SeekBy(float delta)
        {
            SendPayload(new Dictionary<string, object> { ["Command"] = "SeekBy", ["Delta"] = delta });
        }

        private static string FindHelper()
        {
            List<string> candidates = [];

            string pluginDir = Path.GetDirectoryName(typeof(MediaBridge).Assembly.Location);
            if (!string.IsNullOrEmpty(pluginDir))
                candidates.Add(Path.Combine(pluginDir, HelperFileName));

            string gameRoot = Path.GetDirectoryName(Application.dataPath);
            if (!string.IsNullOrEmpty(gameRoot))
                candidates.Add(Path.Combine(gameRoot, HelperFileName));

            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                    return candidate;
            }

            return null;
        }

        public void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        public void Start() => EnsureStarted();

        public void Update()
        {
            lock (_mainThreadQueue)
            {
                while (_mainThreadQueue.Count > 0)
                {
                    try { _mainThreadQueue.Dequeue()?.Invoke(); }
                    catch (Exception ex) { Logging.Warning($"Media event failed: {ex.Message}"); }
                }
            }
        }

        public void OnDestroy()
        {
            if (Instance != this) return;

            QuitHelper();
            Instance = null;
        }

        public void OnApplicationQuit() => QuitHelper();

        private void QuitHelper()
        {
            if (_process == null) return;

            try
            {
                if (!_process.HasExited)
                {
                    _process.StandardInput.WriteLine("quit");
                    _process.StandardInput.Flush();

                    if (!_process.WaitForExit(2500))
                    {
                        _process.Kill();
                        _process.WaitForExit();
                    }
                }
            }
            catch (Exception ex)
            {
                Logging.Warning($"Media helper quit failed: {ex.Message}");
            }
            finally
            {
                _process.Dispose();
                _process = null;
            }
        }

        private void OnDataReceived(string data)
        {
            JObject obj;
            try
            {
                obj = JObject.Parse(data);
            }
            catch (Exception ex)
            {
                Logging.Warning($"Bad line from media helper: {ex.Message}");
                return;
            }

            string eventName = (string)obj["EventName"];
            string sessionId = (string)obj["SessionId"];

            lock (_mainThreadQueue)
            {
                _mainThreadQueue.Enqueue(() => ProcessEvent(eventName, sessionId, obj));
            }
        }

        private void ProcessEvent(string eventName, string sessionId, JObject obj)
        {
            if (string.IsNullOrEmpty(eventName)) return;

            switch (eventName)
            {
                case "AddSession":
                    if (string.IsNullOrEmpty(sessionId) || _sessions.ContainsKey(sessionId)) return;

                    _sessions[sessionId] = new Session { Id = sessionId };
                    if (string.IsNullOrEmpty(_focusId))
                    {
                        _focusId = sessionId;
                        OnMediaChanged?.Invoke();
                    }
                    break;

                case "RemoveSession":
                    if (string.IsNullOrEmpty(sessionId)) return;

                    _sessions.Remove(sessionId);
                    if (string.Equals(_focusId, sessionId, StringComparison.Ordinal))
                    {
                        _focusId = null;
                        OnMediaChanged?.Invoke();
                    }
                    break;

                case "SessionFocusChanged":
                    _focusId = string.IsNullOrEmpty(sessionId) ? null : sessionId;
                    OnMediaChanged?.Invoke();
                    break;

                case "PlaybackStateChanged":
                    if (TrySession(sessionId, out Session playback))
                    {
                        playback.PlaybackStatus = (string)obj["PlaybackStatus"];
                        OnMediaChanged?.Invoke();
                    }
                    break;

                case "MediaPropertyChanged":
                    if (TrySession(sessionId, out Session media))
                    {
                        media.Title = (string)obj["Title"];
                        media.Artist = (string)obj["Artist"];
                        media.Thumbnail = (string)obj["Thumbnail"];
                        OnMediaChanged?.Invoke();
                    }
                    break;

                case "TimelinePropertyChanged":
                    if (TrySession(sessionId, out Session timeline))
                    {
                        timeline.Position = (double?)obj["Position"] ?? 0.0;
                        timeline.StartTime = (double?)obj["StartTime"] ?? 0.0;
                        timeline.EndTime = (double?)obj["EndTime"] ?? 0.0;
                        OnMediaChanged?.Invoke();
                    }
                    break;

                case "HelperError":
                    Logging.Warning("Media helper: " + ((string)obj["Message"] ?? "unknown error"));
                    break;
            }
        }

        private bool TrySession(string sessionId, out Session session)
        {
            session = null;
            return !string.IsNullOrEmpty(sessionId) && _sessions.TryGetValue(sessionId, out session);
        }

        private void SendPayload(Dictionary<string, object> payload)
        {
            if (_process == null || _process.HasExited) return;

            try
            {
                string json = JsonConvert.SerializeObject(payload);
                _process.StandardInput.WriteLine(json);
                _process.StandardInput.Flush();
            }
            catch (Exception ex)
            {
                Logging.Warning($"Media command failed: {ex.Message}");
            }
        }
    }
}
