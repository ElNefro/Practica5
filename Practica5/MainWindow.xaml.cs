using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace sys_programming4
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private Process _notepadProcess;

        public MainWindow()
        {
            InitializeComponent();
            InitializeThreadsUI();
        }

        private void StartNotepadClick(object sender, RoutedEventArgs e)
        {
            try
            {
                Dispatcher.Invoke(() =>
                {
                    NotepadStatus.Text = "Запуск Notepad...";
                });


                _notepadProcess = new Process();
                _notepadProcess.StartInfo = new ProcessStartInfo()
                {
                    FileName = "notepad.exe",
                    UseShellExecute = false,
                    CreateNoWindow = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                _notepadProcess.EnableRaisingEvents = true;
                _notepadProcess.Exited += OnNotepadExited;

                _notepadProcess.Start();

                Dispatcher.Invoke(() =>
                {
                    NotepadStatus.Text = "Notepad запущен";
                });

            }
            catch (Exception ex)
            {
                NotepadStatus.Text = $"Ошибка: {ex.Message}";
            }
        }

        private void OnNotepadExited(object sender, EventArgs e)
        {
            var notepadProcesses = Process.GetProcessesByName("notepad");

            Dispatcher.Invoke(() =>
            {
                if (notepadProcesses != null && !_notepadProcess.HasExited)
                {
                    _notepadProcess.Exited -= OnNotepadExited;
                    _notepadProcess = null;

                    try
                    {
                        foreach (var process in notepadProcesses)
                        {
                            process.Kill();
                            process.Dispose();
                        }
                    }
                    catch (Exception ex)
                    {
                        NotepadStatus.Text = $"Ошибка: {ex.Message}";
                    }
                }
                NotepadStatus.Text = "Notepad завершен";
            });
        }





        private CancellationTokenSource _cancellationTokenSource;
        private bool _isUploading = false;

        private async void UploadFileClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var openFileDialog = new Microsoft.Win32.OpenFileDialog();
                openFileDialog.Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*";

                if (openFileDialog.ShowDialog() == true)
                {
                    _isUploading = true;
                    _cancellationTokenSource = new CancellationTokenSource();

                    ProgressBar.Value = 0;
                    Dispatcher.Invoke(() => Text.Content = "Подготовка к загрузке...");
                    UploadFile.IsEnabled = false;

                    await Task.Run(() => LoadFile(openFileDialog.FileName, _cancellationTokenSource.Token));
                }
            }
            catch (OperationCanceledException)
            {
                Dispatcher.Invoke(() => Text.Content = "Загрузка отменена");
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() => Text.Content = $"Ошибка: {ex.Message}");
            }
            finally
            {
                _isUploading = false;
                Dispatcher.Invoke(() =>
                {
                    UploadFile.IsEnabled = true;

                });
            }
        }


        private void StopClick(object sender, RoutedEventArgs e)
        {
            if (_isUploading && _cancellationTokenSource != null)
            {
                _cancellationTokenSource.Cancel();
                Stop.IsEnabled = false;
                Dispatcher.Invoke(() => Text.Content = "Загрузка отменена");
            }
        }



        private void LoadFile(string filePath, CancellationToken cancellationToken)
        {
            try
            {
                Dispatcher.Invoke(() => Text.Content = "Чтение файла...");

                FileInfo fileInfo = new FileInfo(filePath);
                long totalBytes = fileInfo.Length;
                int totalLoadTimeMs = 10000;
                int updateIntervalMs = 100;
                int steps = totalLoadTimeMs / updateIntervalMs;
                int currentStep = 0;

                for (int i = 0; i <= steps; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    int progress = (i * 100) / steps;

                    Dispatcher.Invoke(() =>
                    {
                        ProgressBar.Value = progress;
                        Text.Content = $"Загрузка... {progress}% (Осталось: {((steps - i) * updateIntervalMs) / 1000.0:F1} сек)";
                    });

                    Thread.Sleep(updateIntervalMs);
                    currentStep = i;
                }

                Dispatcher.Invoke(() => Text.Content = "Обработка данных файла...");

                for (int i = 0; i <= 20; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Thread.Sleep(100);
                }

                Dispatcher.Invoke(() =>
                {
                    ProgressBar.Value = 100;
                    Text.Content = $"Файл успешно загружен! Размер: {FormatBytes(totalBytes)}";
                });
            }
            catch (OperationCanceledException)
            {
                Dispatcher.Invoke(() => Text.Content = $"Загрузка была отменена");
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() => Text.Content = $"Ошибка при загрузке: {ex.Message}");
            }
        }


        private string FormatBytes(long bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB" };
            int counter = 0;
            decimal number = bytes;

            while (Math.Round(number / 1024) >= 1)
            {
                number /= 1024;
                counter++;
            }

            return $"{number:n1} {suffixes[counter]}";
        }




        private int _sharedCounter = 0;
        private readonly object _lockObject = new object();
        private string _thread1Status = "";
        private string _thread2Status = "";
        private void StartCounterClick(object sender, RoutedEventArgs e)
        {
            try
            {
                int iterations = 1000;

                var _thread1 = new Thread(() => IncrementCounter(iterations, "Поток 1"));
                _thread1.IsBackground = true;
                _thread1.Start();

                var _thread2 = new Thread(() => IncrementCounter(iterations, "Поток 2"));
                _thread2.IsBackground = true;
                _thread2.Start();


                Thread monitorThread = new Thread(() =>
                {
                    _thread1.Join();
                    _thread2.Join();

                    Dispatcher.Invoke(() =>
                    {
                        Counter.Text = $"Оба потока завершены. Итог: {_sharedCounter}";
                    });
                });
                monitorThread.IsBackground = true;
                monitorThread.Start();

                Dispatcher.Invoke(() =>
                {
                    Counter.Text = $"Оба потока завершены. Итог: {_sharedCounter}";
                });
            }
            catch (Exception ex)
            {

                throw;
            }
        }




        private void IncrementCounter(int iterations, string threadName)
        {
            try
            {
                for (int i = 0; i < iterations; i++)
                {
                    int currentValue;
                    lock (_lockObject)
                    {
                        _sharedCounter++;
                        currentValue = _sharedCounter;
                    }

                    if (threadName == "Поток 1")
                    {
                        _thread1Status = $"{threadName}: {i + 1}/{iterations}";
                    }
                    else
                    {
                        _thread2Status = $"{threadName}: {i + 1}/{iterations}";
                    }

                    if (i % 10 == 0)
                    {
                        Dispatcher.Invoke(() =>
                        {
                            Counter.Text = currentValue.ToString();
                            StatusCounter.Text = $"{_thread1Status}\n{_thread2Status}";
                        });
                    }

                    Thread.Sleep(10);
                }

                Dispatcher.Invoke(() =>
                {
                    StatusCounter.Text = $"{threadName} завершен";
                });
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    StatusCounter.Text = $"Ошибка в {threadName}: {ex.Message}";
                });
            }
        }




        private List<int> _sharedCollection = new List<int>();
        private SemaphoreSlim _semaphore = new SemaphoreSlim(3, 3);
        private CancellationTokenSource _cancellationTokenSource2;

        private string[] _threadStatuses = new string[10];
        private int[] _threadProgress = new int[10];
        private string[] _threadNames = new string[10];


        private void InitializeThreadsUI()
        {
            ThreadsContainer.Children.Clear();

            for (int i = 0; i < 10; i++)
            {
                _threadNames[i] = $"Поток {i + 1}";
                _threadStatuses[i] = "Ожидание";
                _threadProgress[i] = 0;
            }

            for (int i = 0; i < 10; i++)
            {
                var border = new Border()
                {
                    BorderBrush = Brushes.LightGray,
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(5)
                };

                var stackPanel = new StackPanel();

                var nameText = new TextBlock()
                {
                    Text = _threadNames[i],
                    FontWeight = FontWeights.SemiBold,
                    Name = $"ThreadName_{i}"
                };

                var progressBar = new ProgressBar()
                {
                    Height = 20,
                    Minimum = 0,
                    Maximum = 100,
                    Value = _threadProgress[i],
                    Name = $"ProgressBar_{i}"
                };

                var statusText = new TextBlock()
                {
                    Text = _threadStatuses[i],
                    FontSize = 11,
                    Foreground = Brushes.DarkGray,
                    Name = $"StatusText_{i}"
                };

                stackPanel.Children.Add(nameText);
                stackPanel.Children.Add(progressBar);
                stackPanel.Children.Add(statusText);
                border.Child = stackPanel;

                RegisterName($"ProgressBar_{i}", progressBar);
                RegisterName($"StatusText_{i}", statusText);


                ThreadsContainer.Children.Add(border);
            }
        }


        private async void StartThreadsClick(object sender, RoutedEventArgs e)
        {
            StartThreads.IsEnabled = false;

            try
            {
                _sharedCollection.Clear();
                for (int i = 0; i < 50; i++)
                {
                    _sharedCollection.Add(i);
                }

                _cancellationTokenSource = new CancellationTokenSource();

                for (int i = 0; i < 10; i++)
                {
                    _threadProgress[i] = 0;
                    _threadStatuses[i] = "Ожидание семафора";
                    UpdateThreadUI(i);
                }

                List<Task> tasks = new List<Task>();
                for (int i = 0; i < 10; i++)
                {
                    int threadNumber = i;
                    tasks.Add(Task.Run(() => ProcessCollection(threadNumber, _cancellationTokenSource.Token)));
                }

                _ = Task.Run(async () =>
                {
                    await Task.WhenAll(tasks);
                    Dispatcher.Invoke(() => StartThreads.IsEnabled = true);
                });

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
                StartThreads.IsEnabled = true;
            }
        }



        private async Task ProcessCollection(int threadNumber, CancellationToken cancellationToken)
        {
            try
            {
                UpdateThreadStatus(threadNumber, "Ожидание семафора...");

                await _semaphore.WaitAsync(cancellationToken);

                try
                {
                    UpdateThreadStatus(threadNumber, "Обработка...");

                    Random rnd = new Random();
                    int itemsToProcess = rnd.Next(3, 8);
                    int processedCount = 0;

                    for (int i = 0; i < itemsToProcess; i++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        await Task.Delay(rnd.Next(300, 800), cancellationToken);

                        lock (_sharedCollection)
                        {
                            if (_sharedCollection.Count > 0)
                            {
                                int item = _sharedCollection[0];
                                _sharedCollection.RemoveAt(0);
                                processedCount++;
                            }
                        }

                        int progress = (processedCount * 100) / itemsToProcess;
                        UpdateThreadProgress(threadNumber, progress);
                        UpdateThreadStatus(threadNumber, $"Обработано: {processedCount}/{itemsToProcess}");
                    }

                    UpdateThreadProgress(threadNumber, 100);
                    UpdateThreadStatus(threadNumber, "Завершен ✓");

                }
                finally
                {
                    _semaphore.Release();
                }
            }
            catch (OperationCanceledException)
            {
                UpdateThreadStatus(threadNumber, "Отменен ✗");
            }
            catch (Exception ex)
            {
                UpdateThreadStatus(threadNumber, $"Ошибка: {ex.Message}");
            }
        }

        private void UpdateThreadStatus(int threadNumber, string status)
        {
            _threadStatuses[threadNumber] = status;
            UpdateThreadUI(threadNumber);
        }

        private void UpdateThreadProgress(int threadNumber, int progress)
        {
            _threadProgress[threadNumber] = progress;
            UpdateThreadUI(threadNumber);
        }

        private void UpdateThreadUI(int threadNumber)
        {
            Dispatcher.Invoke(() =>
            {
                var progressBar = FindName($"ProgressBar_{threadNumber}") as ProgressBar;
                var statusText = FindName($"StatusText_{threadNumber}") as TextBlock;

                if (progressBar != null)
                    progressBar.Value = _threadProgress[threadNumber];

                if (statusText != null)
                    statusText.Text = _threadStatuses[threadNumber];
            });
        }
    }
}