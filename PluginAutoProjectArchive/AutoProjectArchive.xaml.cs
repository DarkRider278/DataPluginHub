using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Forms;
using PluginInterface;
using Path = System.IO.Path;

namespace PluginAutoProjectArchive
{
    /// <summary>
    /// Interaktionslogik für UserControl1.xaml
    /// </summary>
    public partial class AutoProjectArchive : PluginBase
    {
        private List<string> _dirs=new List<string>();
        private string _tempPath,_tempPath2;
        private string _ocServer;
        private string _ocPath;
        private string _ocUser;
        private string _ocPwd;
        private string _customPrefix;
        private bool _useDatePrefix;
        private bool _useUpload;
 
        public AutoProjectArchive()
        {
            _pluginName = "AUTOPROJECTARCHIVE";
            _description = "Auto Project Archive";
            InitializeComponent();
        }

        public override List<string> GetSettings()
        {
            List<string> r = base.GetSettings();
            foreach (string path in lb_path.Items)
            {
                r.Add(string.Format("{0}=={1}", "source", path));
            }

            return r;
        }

        public override void SetSettings(List<string> setting)
        {
            List<string> valid = new List<string>();
            foreach (string s in setting)
            {
                if (s.Contains("=="))
                    valid.Add(s);
                else
                    LogMessageWarn("Invalid setting ignored: " + s);
            }

            base.SetSettings(valid);
            foreach (string s in valid)
            {
                string[] s2 = s.Split(new[] { "==" }, StringSplitOptions.None);
                switch (s2[0])
                {
                    case "source":
                        lb_path.Items.Add(s2[1]);
                        break;
                }
            }
        }

        private void Btn_path_add_Click(object sender, RoutedEventArgs e)
        {
            FolderBrowserDialog fbd = new FolderBrowserDialog();
            if (fbd.ShowDialog() == DialogResult.OK)
            {
                lb_path.Items.Add(fbd.SelectedPath);
            }
        }

        private void Btn_path_del_Click(object sender, RoutedEventArgs e)
        {
            int i = lb_path.SelectedIndex;
            if (i < 0)
                return;
            lb_path.Items.RemoveAt(i);
        }

        private void Btn_path_zip_Click(object sender, RoutedEventArgs e)
        {
            FolderBrowserDialog fbd = new FolderBrowserDialog
            {
                SelectedPath = tb_path_zip.Text, ShowNewFolderButton = true
            };
            if (fbd.ShowDialog() == DialogResult.OK)
            {
                tb_path_zip.Text = fbd.SelectedPath;
            }
        }

        private void Btn_execute_Click(object sender, RoutedEventArgs e)
        {
            Archive(true);
        }

        private int _running;

        private void Archive(bool asthread)
        {
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                LogMessageWarn("Archive is already running");
                return;
            }

            SetExecuteEnabled(false);
            try
            {
                if (Dispatcher.CheckAccess())
                    ReadSettings();
                else
                    Dispatcher.Invoke(ReadSettings);

                if (asthread)
                {
                    Thread t = new Thread(RunGuarded);
                    t.IsBackground = true;
                    t.Start();
                }
                else
                {
                    RunGuarded();
                }
            }
            catch (Exception exc)
            {
                LogMessageError("Archive Failed", exc);
                EndRun();
            }
        }

        private void ReadSettings()
        {
            _dirs.Clear();
            foreach (string path in lb_path.Items)
            {
                _dirs.Add(path);
            }

            _tempPath = tb_path_zip.Text.Trim();
            _tempPath2 = tb_path_zip_2.Text.Trim();
            _ocServer = tb_oc_server.Text.Trim();
            _ocUser = tb_oc_user.Text;
            _ocPwd = tb_oc_pwd.Password;
            _ocPath = tb_oc_path.Text.Trim();
            _customPrefix = tb_custom_prefix.Text.Trim();
            _useDatePrefix = cb_dateprefix.IsChecked == true;
            _useUpload = cb_upload.IsChecked == true;
            if (!_ocPath.StartsWith("/"))
                _ocPath = "/" + _ocPath;
            if (!_ocPath.EndsWith("/"))
                _ocPath = _ocPath + "/";
        }

        private void SetExecuteEnabled(bool enabled)
        {
            Dispatcher.BeginInvoke(new Action(() => btn_execute.IsEnabled = enabled));
        }

        private void EndRun()
        {
            Interlocked.Exchange(ref _running, 0);
            SetExecuteEnabled(true);
        }

        private void RunGuarded()
        {
            try
            {
                Run();
            }
            finally
            {
                EndRun();
            }
        }

        private bool Validate()
        {
            if (_dirs.Count == 0)
            {
                LogMessageError("Archive aborted: no source folder selected");
                return false;
            }

            foreach (string d in _dirs)
            {
                if (!Directory.Exists(d))
                {
                    LogMessageError("Archive aborted: source folder not found: " + d);
                    return false;
                }
            }

            if (string.IsNullOrEmpty(_tempPath))
            {
                LogMessageError("Archive aborted: Zip Destination is empty");
                return false;
            }

            if (!Directory.Exists(_tempPath))
            {
                LogMessageError("Archive aborted: Zip Destination not found: " + _tempPath);
                return false;
            }

            if (!string.IsNullOrEmpty(_tempPath2) && !Directory.Exists(_tempPath2))
            {
                LogMessageError("Archive aborted: Zip Destination 2 not found: " + _tempPath2);
                return false;
            }

            foreach (string d in _dirs)
            {
                foreach (string dest in new[] { _tempPath, _tempPath2 })
                {
                    if (!string.IsNullOrEmpty(dest) && IsInside(dest, d))
                    {
                        LogMessageError(string.Format("Archive aborted: Zip Destination '{0}' is inside source folder '{1}'", dest, d));
                        return false;
                    }
                }
            }

            if (_useUpload && (string.IsNullOrEmpty(_ocServer) || string.IsNullOrEmpty(_ocUser)))
            {
                LogMessageError("Archive aborted: Owncloud Server or User is empty");
                return false;
            }

            return true;
        }

        private void Run()
        {
            try
            {
                if (!Validate())
                    return;

                List<string> parts = new List<string>();
                if (_useDatePrefix)
                    parts.Add(string.Format("{0:yyyyMMdd}", DateTime.Now));
                if (!string.IsNullOrEmpty(_customPrefix))
                    parts.Add(_customPrefix);
                string prefix = string.Join("_", parts);

                bool hasErrors = false;
                HashSet<string> usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                List<string> fs = new List<string>();
                LogMessageInfo("Starting Zipping...");
                foreach (string path in _dirs)
                {
                    string name = GetUniqueName(path, usedNames);
                    string f = prefix.Length > 0 ? string.Format("{0}_{1}.zip", prefix, name) : name + ".zip";
                    LogMessageInfo("Starting Zip: " + name);
                    string p = Path.Combine(_tempPath, f);
                    try
                    {
                        if (File.Exists(p))
                            File.Delete(p);
                        ZipFile.CreateFromDirectory(path, p, CompressionLevel.Optimal, false);
                        fs.Add(p);
                    }
                    catch (Exception e)
                    {
                        hasErrors = true;
                        LogMessageError("Zip failed: " + name, e);
                        continue;
                    }

                    if (!string.IsNullOrEmpty(_tempPath2))
                    {
                        LogMessageInfo("Copy File: " + f);
                        try
                        {
                            string p2 = Path.Combine(_tempPath2, f);
                            if (File.Exists(p2))
                                File.Delete(p2);
                            File.Copy(p, p2);
                        }
                        catch (Exception e)
                        {
                            hasErrors = true;
                            LogMessageError("Copy failed: " + f, e);
                        }
                    }

                    LogMessageInfo("Finish Zip: " + name);
                }

                LogMessageInfo("...Finish Zipping");
                if (_useUpload && fs.Count > 0)
                {
                    try
                    {
                        using (HttpClient c = CreateWebDavClient())
                        {
                            LogMessageInfo("Starting Upload...");
                            string remoteDir = _ocPath;
                            if (prefix.Length > 0)
                            {
                                remoteDir = _ocPath + prefix + "/";
                                WebDavCreateDirectory(c, remoteDir);
                            }

                            foreach (string fi in fs)
                            {
                                string fn = Path.GetFileName(fi);
                                LogMessageInfo("Start Upload File: " + fn);
                                try
                                {
                                    using (Stream s = new FileStream(fi, FileMode.Open, FileAccess.Read))
                                    {
                                        if (!WebDavUpload(c, remoteDir + fn, s))
                                        {
                                            hasErrors = true;
                                            LogMessageError("Error Uploading File:" + fn);
                                            continue;
                                        }
                                    }
                                }
                                catch (Exception e)
                                {
                                    hasErrors = true;
                                    LogMessageError("Error Uploading File:" + fn, e);
                                    continue;
                                }

                                LogMessageInfo("Finish Upload File: " + fn);
                            }

                            LogMessageInfo("...Finish Upload");
                        }
                    }
                    catch (Exception e)
                    {
                        hasErrors = true;
                        LogMessageError("Upload failed", e);
                    }
                }

                if (hasErrors)
                    LogMessageError("Archive finished with errors");
                else
                    LogMessageInfo("Archive finished");
            }
            catch (Exception exc)
            {
                LogMessageError("Archive Failed", exc);
            }
        }

        private static bool IsInside(string child, string parent)
        {
            string c = Path.GetFullPath(child).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string p = Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return c.StartsWith(p, StringComparison.OrdinalIgnoreCase);
        }

        private static string GetUniqueName(string path, HashSet<string> used)
        {
            string full = Path.GetFullPath(path);
            string root = Path.GetPathRoot(full);
            string name;
            if (string.Equals(full, root, StringComparison.OrdinalIgnoreCase))
                name = root.Length > 0 && char.IsLetter(root[0]) ? root.Substring(0, 1) : "root";
            else
                name = Path.GetFileName(full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            name = name.Replace(" ", "_");

            string unique = name;
            int i = 2;
            while (!used.Add(unique))
            {
                unique = name + "_" + i;
                i++;
            }

            return unique;
        }

        private HttpClient CreateWebDavClient()
        {
            string server = _ocServer.TrimEnd('/');
            var c = new HttpClient { BaseAddress = new Uri(server + "/remote.php/webdav"), Timeout = Timeout.InfiniteTimeSpan };
            byte[] cred = Encoding.UTF8.GetBytes(_ocUser + ":" + _ocPwd);
            c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(cred));
            return c;
        }

        private static string WebDavPath(HttpClient c, string path)
        {
            return c.BaseAddress.AbsolutePath.TrimEnd('/') + "/" + path.TrimStart('/');
        }

        private static void WebDavCreateDirectory(HttpClient c, string path)
        {
            var req = new HttpRequestMessage(new HttpMethod("MKCOL"), WebDavPath(c, path));
            using (HttpResponseMessage r = c.SendAsync(req).GetAwaiter().GetResult())
            {
                // 405 = Verzeichnis existiert bereits
                if (!r.IsSuccessStatusCode && (int)r.StatusCode != 405)
                    r.EnsureSuccessStatusCode();
            }
        }

        private static bool WebDavUpload(HttpClient c, string path, Stream s)
        {
            var content = new StreamContent(s);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
            using (HttpResponseMessage r = c.PutAsync(WebDavPath(c, path), content).GetAwaiter().GetResult())
            {
                return r.IsSuccessStatusCode;
            }
        }

        private void Btn_path_zip_2_Click(object sender, RoutedEventArgs e)
        {
            FolderBrowserDialog fbd = new FolderBrowserDialog
            {
                SelectedPath = tb_path_zip_2.Text,
                ShowNewFolderButton = true
            };
            if (fbd.ShowDialog() == DialogResult.OK)
            {
                tb_path_zip_2.Text = fbd.SelectedPath;
            }
        }

        public override void InternData(string source, string data)
        {
            if (data == "ARCHIVE")
            {
                Archive(source!= "CMDLINE");
            }
        }

        public override string GetPluginInfo()
        {
            string s =
                "\nPlugin: " + PluginName + "\n\n" +
                "Description:\n" +
                "Zip Folders to destination folder and upload it to cloud.\n\n" +
                "CmdLine Commands:\n" +
                "ARCHIVE\n\tExecute Backup";
            return s;
        }
    }
}
