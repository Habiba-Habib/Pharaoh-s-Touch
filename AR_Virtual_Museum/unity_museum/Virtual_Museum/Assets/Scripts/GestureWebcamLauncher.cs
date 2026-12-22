#if UNITY_EDITOR_WIN
using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PharaohsTouch
{
    // Editor Play Mode owns only the webcam process it starts.
    public sealed class GestureWebcamLauncher : MonoBehaviour
    {
        private Process service;
        private string stopFile;
        private volatile string lastError;
        private volatile bool cameraReady;
        private bool reportedReady, reportedDelay;
        private float launchedAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (SceneManager.GetActiveScene().name != "TutankhamunGallery") return;
            if (FindFirstObjectByType<GestureWebcamLauncher>() != null) return;
            new GameObject("Museum Webcam Launcher").AddComponent<GestureWebcamLauncher>();
        }

        private IEnumerator Start()
        {
            var server = FindFirstObjectByType<GestureTcpServer>();
            // Give an independently started service time to reconnect.
            yield return new WaitForSecondsRealtime(1.5f);
            if (server != null && server.Connected) yield break;
            try { Launch(); }
            catch (Exception error) { UnityEngine.Debug.LogWarning("Could not start museum webcam: " + error.Message); }
        }

        private static bool IsAscii(string path)
        {
            foreach (char c in path) if (c > 127) return false;
            return true;
        }

        private static string PythonExecutable(string environment)
        {
            string python = Path.Combine(environment, "Scripts", "python.exe");
            if (!File.Exists(python)) throw new FileNotFoundException("Museum .venv Python was not found.", python);
            if (IsAscii(python)) return python;

            // MediaPipe's native graph loader needs an ASCII path on Windows.
            uint hash = 2166136261;
            foreach (char c in environment.ToLowerInvariant()) hash = unchecked((hash ^ c) * 16777619);
            string alias = Path.Combine(Path.GetTempPath(), "PharaohsTouchPython-" + hash.ToString("x8"));
            if (!IsAscii(alias)) throw new IOException("The Windows temporary folder must have an ASCII path for MediaPipe.");
            string aliasPython = Path.Combine(alias, "Scripts", "python.exe");
            if (!File.Exists(aliasPython))
            {
                var start = new ProcessStartInfo {
                    FileName = "cmd.exe",
                    Arguments = "/d /c mklink /J \"" + alias + "\" \"" + environment + "\"",
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true
                };
                using (var junction = Process.Start(start))
                {
                    string output = junction.StandardOutput.ReadToEnd();
                    string error = junction.StandardError.ReadToEnd();
                    junction.WaitForExit();
                    if (junction.ExitCode != 0) throw new IOException("Could not create Python path: " + output + error);
                }
            }
            return aliasPython;
        }

        private void Launch()
        {
            var project = new DirectoryInfo(Application.dataPath).Parent?.Parent?.Parent;
            if (project == null || !File.Exists(Path.Combine(project.FullName, "python_gesture_service", "main.py")))
                throw new DirectoryNotFoundException("Museum Python service folder was not found.");
            string python = PythonExecutable(Path.Combine(project.FullName, ".venv"));
            stopFile = Path.Combine(Path.GetTempPath(), "PharaohsTouchStop-" + Guid.NewGuid().ToString("N") + ".flag");
            var start = new ProcessStartInfo {
                FileName = python,
                Arguments = "-m python_gesture_service.main --stop-file \"" + stopFile + "\"",
                WorkingDirectory = project.FullName,
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            service = new Process { StartInfo = start };
            service.OutputDataReceived += (_, e) => {
                if (e.Data != null && e.Data.StartsWith("Webcam ") && e.Data.Contains(" ready "))
                    cameraReady = true;
            };
            service.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) lastError = e.Data; };
            try
            {
                service.Start();
                service.BeginOutputReadLine();
                service.BeginErrorReadLine();
            }
            catch
            {
                service.Dispose();
                service = null;
                throw;
            }
            UnityEngine.Debug.Log("Museum webcam service started.");
            launchedAt = Time.realtimeSinceStartup;
        }

        private void Update()
        {
            if (service == null) return;
            if (!service.HasExited)
            {
                if (cameraReady && !reportedReady)
                {
                    reportedReady = true;
                    UnityEngine.Debug.Log("Museum webcam is ready.");
                }
                if (!cameraReady && !reportedDelay && Time.realtimeSinceStartup - launchedAt > 10f)
                {
                    reportedDelay = true;
                    UnityEngine.Debug.LogWarning("Museum webcam has not opened yet. Check Windows camera permissions and close other camera apps.");
                }
                return;
            }
            if (service.ExitCode != 0)
                UnityEngine.Debug.LogWarning("Museum webcam service exited. " + lastError);
            service.Dispose();
            service = null;
            if (stopFile != null && File.Exists(stopFile)) File.Delete(stopFile);
        }

        private void OnDestroy()
        {
            if (service == null) return;
            try
            {
                if (!service.HasExited)
                {
                    File.WriteAllText(stopFile, "stop");
                    if (!service.WaitForExit(2000)) service.Kill();
                }
                if (service.HasExited && stopFile != null && File.Exists(stopFile)) File.Delete(stopFile);
            }
            catch (Exception error) { UnityEngine.Debug.LogWarning("Webcam shutdown: " + error.Message); }
            finally { service.Dispose(); service = null; }
        }
    }
}
#endif
