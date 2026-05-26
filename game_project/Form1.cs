using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Media;
using System.Windows.Forms;
using System.IO;
using System.Text.Json;
namespace game_project
{
    public partial class MemoryGame : Form
    {
        private int gridSize = 3;
        private int activeSquares = 3;
        private int currentLevel = 1;
        private int lives = 3;
        private int mistakesInLevel = 0;
        private bool isInputBlocked = false;
        private bool isFullScreen = true;

        // 遊戲紀錄變數
        private DateTime gameStartTime;
        private DateTime gameEndTime;

        // UI 元件
        private Label lblInfo;
        private Label lblGreeting; // 顯示吉祥話的標籤
        private Panel topPanel;
        private Panel gameArea;
        private TableLayoutPanel gridLayout;

        // 資源載入 (請確認路徑與檔案存在，否則會跳錯)
        private Image imgDefault = Image.FromFile("assets/default.png");
        private Image imgActive = Image.FromFile("assets/active.png");
        private Image imgSuccess = Image.FromFile("assets/success.png");

        // 音效載入 (支援 .wav 格式)
        private SoundPlayer sndCorrect = new SoundPlayer("assets/correct.wav");
        private SoundPlayer sndWrong = new SoundPlayer("assets/wrong.wav");
        private SoundPlayer sndCelebrate = new SoundPlayer("assets/celebrate.wav");

        // 將 PictureBox 改為 Button
        private List<Button> correctTiles = new List<Button>();
        private int userSelectionCount = 0;

        // 馬年吉祥話題庫
        private string[] horseGreetings = { "馬到成功！", "龍馬精神！", "一馬當先！", "馬年大吉！", "金馬輝煌！", "馬上有錢！" };
        private Random rng = new Random();

        // 取代 await 的計時器
        private Timer patternTimer;
        private Timer actionTimer;
        private int patternStep = 0;
        private string pendingAction = "";

        // 新增 UI 元件
        private Button btnStart;
        private Label lblTimer;

        // 新增倒數計時變數 (毫秒)
        private int memorizeTimeLeft = 0;
        //彩帶特效
        private Timer celebrationTimer;
        private List<Panel> confettiList = new List<Panel>();
        private int celebrationTicks = 0;
        //排行榜UI
        private Label lblSidebarLeaderboard;
        
        public MemoryGame()
        {
            this.Text = "記憶遊戲";
            this.WindowState = FormWindowState.Maximized;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.FromArgb(43, 89, 133);
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.KeyDown += MemoryGame_KeyDown;

            SetupUI();
            SetupTimers();
            RefreshSidebarLeaderboard();
            typeof(Panel).InvokeMember("DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, gameArea, new object[] { true });

        }
        //基礎介面建置
        private void SetupUI()
        {
            topPanel = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Color.FromArgb(30, 60, 90) };
            lblInfo = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = Color.White,
                Font = new Font("Microsoft JhengHei", 18, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };
            topPanel.Controls.Add(lblInfo);
            this.Controls.Add(topPanel);

            int sideLength = (int)(Screen.PrimaryScreen.Bounds.Height * 0.7);
            gameArea = new Panel
            {
                Size = new Size(sideLength, sideLength),
                BackColor = Color.Transparent
            };
            this.Controls.Add(gameArea);

            // 建立顯示吉祥話的 Label
            lblGreeting = new Label
            {
                ForeColor = Color.Gold,
                Font = new Font("Microsoft JhengHei", 24, FontStyle.Bold),
                AutoSize = true,
                BackColor = Color.Transparent,
                Text = ""
            };
            this.Controls.Add(lblGreeting);

          
            lblTimer = new Label
            {
                ForeColor = Color.OrangeRed,
                Font = new Font("Microsoft JhengHei", 24, FontStyle.Bold),
                AutoSize = true,
                BackColor = Color.Transparent,
                Text = ""
            };
            this.Controls.Add(lblTimer);

            // 開始遊戲按鈕
            btnStart = new Button
            {
                Text = "開始遊戲",
                Font = new Font("Microsoft JhengHei", 28, FontStyle.Bold),
                Size = new Size(250, 80),
                BackColor = Color.LightGreen,
                ForeColor = Color.DarkSlateGray,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnStart.FlatAppearance.BorderSize = 0;
            btnStart.Click += BtnStart_Click;
            this.Controls.Add(btnStart);
            btnStart.BringToFront(); // 確保按鈕在最上層

            this.Resize += (s, e) => {
                // 遊戲區置中
                gameArea.Location = new Point((this.ClientSize.Width - gameArea.Width) / 2,
                                            (this.ClientSize.Height - gameArea.Height + topPanel.Height) / 2);

                // [右側] 常駐排行榜：靠在遊戲區右邊 50px
                lblSidebarLeaderboard.Location = new Point(gameArea.Right + 50, gameArea.Top);

                //[左側] 計時器：靠在遊戲區左邊 250px (上方)
                lblTimer.Location = new Point(gameArea.Left - 250, gameArea.Top);

                // [左側] 吉祥話：靠在遊戲區左邊 250px (下方，與計時器錯開)
                // 改放到左側，完全避開右邊的排行榜
                lblGreeting.Location = new Point(gameArea.Left - 250, gameArea.Top + 150);

                // 開始按鈕置中
                btnStart.Location = new Point((this.ClientSize.Width - btnStart.Width) / 2,
                                              (this.ClientSize.Height - btnStart.Height) / 2);
            };
            //排行榜UI
            lblSidebarLeaderboard = new Label
            {
                ForeColor = Color.White,
                Font = new Font("Microsoft JhengHei", 14, FontStyle.Bold),
                AutoSize = true,
                BackColor = Color.FromArgb(50, 0, 0, 0), // 半透明背景增加質感
                Padding = new Padding(10),
                Text = "排行榜讀取中..."
            };
            this.Controls.Add(lblSidebarLeaderboard);

        }
        private void BtnStart_Click(object sender, EventArgs e)
        {
            btnStart.Visible = false; // 隱藏按鈕
            ResetFullGame();          // 重置參數並開始第一關
        }
        private void SetupTimers()
        {
            // 負責開局閃爍題目的計時器
            patternTimer = new Timer();
            patternTimer.Tick += PatternTimer_Tick;

            // 負責處理過關/扣命延遲的計時器
            actionTimer = new Timer();
            actionTimer.Tick += ActionTimer_Tick;
        }

        private void UpdateUIInfo()
        {
            lblInfo.Text = $"Level: {currentLevel}  |  Lives: {lives}  |  Mistakes: {mistakesInLevel}/3";
        }

        // 加入參數 autoShowPattern，預設為 true 以相容其他呼叫
        private void InitLevel(bool autoShowPattern = true)
        {
            UpdateUIInfo();
            lblGreeting.Text = ""; // 新關卡清空吉祥話

            // 暫停排版更新，避免看到格子一顆一顆加進去的畫面
            gameArea.SuspendLayout();

            foreach (Control ctrl in gameArea.Controls)
            {
                ctrl.Dispose();
            }
            gameArea.Controls.Clear();
            correctTiles.Clear();

            gridLayout = new TableLayoutPanel
            {
                RowCount = gridSize,
                ColumnCount = gridSize,
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            typeof(TableLayoutPanel).InvokeMember("DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, gridLayout, new object[] { true });

            for (int i = 0; i < gridSize; i++)
            {
                gridLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / gridSize));
                gridLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / gridSize));
            }

            GenerateGrid();
            gameArea.Controls.Add(gridLayout);

            // 恢復排版並重繪
            gameArea.ResumeLayout(true);

            // 根據參數決定是否立刻展示題目
            if (autoShowPattern)
            {
                ShowPattern();
            }
        }

        private void GenerateGrid()
        {
            List<int> indices = Enumerable.Range(0, gridSize * gridSize).ToList();

            for (int i = 0; i < indices.Count; i++)
            {
                int randomIndex = rng.Next(i, indices.Count);
                int temp = indices[i];
                indices[i] = indices[randomIndex];
                indices[randomIndex] = temp;
            }

            HashSet<int> targetIndices = new HashSet<int>(indices.Take(activeSquares));

            for (int i = 0; i < gridSize * gridSize; i++)
            {
                // 使用 Button
                Button btn = new Button
                {
                    Dock = DockStyle.Fill,
                    BackgroundImage = imgDefault,
                    BackgroundImageLayout = ImageLayout.Stretch,
                    BackColor = Color.Transparent,
                    Margin = new Padding(4),
                    Cursor = Cursors.Hand,
                    FlatStyle = FlatStyle.Flat // 讓 Button 看起來像圖片
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = Color.Transparent;
                btn.FlatAppearance.MouseDownBackColor = Color.Transparent;

                if (targetIndices.Contains(i))
                {
                    btn.Tag = "Correct";
                    correctTiles.Add(btn);
                }

                btn.Click += OnTileClick;
                gridLayout.Controls.Add(btn);
            }
        }

        private void FlipButtons(List<Button> tiles, bool showActive)
        {
            gridLayout.SuspendLayout();
            foreach (var btn in tiles)
            {
                btn.BackgroundImage = showActive ? imgActive : imgDefault;
            }
            gridLayout.ResumeLayout(true);
        }

        // --- Timer 邏輯區段 ---

        private void ShowPattern()
        {
            isInputBlocked = true;
            patternStep = 0;
            lblTimer.Text = "準備...";
            lblTimer.ForeColor = Color.Gold;

            patternTimer.Interval = 800; // 第一段等待 800ms 讓玩家準備
            patternTimer.Start();
        }

        private void PatternTimer_Tick(object sender, EventArgs e)
        {
            if (patternStep == 0)
            {
                // 翻轉正確方塊
                FlipButtons(correctTiles, true);

                // 切換成「倒數模式」
                memorizeTimeLeft = 3000;     // 記憶時間：3000 毫秒 (3 秒)
                patternTimer.Interval = 100; // 每 100 毫秒跳動一次
                patternStep = 1;
                UpdateTimerDisplay();
            }
            else if (patternStep == 1)
            {
                // 每次扣除 100 毫秒
                memorizeTimeLeft -= 100;
                UpdateTimerDisplay();

                if (memorizeTimeLeft <= 0)
                {
                    // 時間到！蓋回方塊，停止計時並開放點擊
                    FlipButtons(correctTiles, false);
                    patternTimer.Stop();

                    lblTimer.ForeColor = Color.LightGreen;
                    lblTimer.Text = "開始作答！";

                    isInputBlocked = false;
                    userSelectionCount = 0;
                }
            }
        }

        private void TriggerActionDelay(int delayMs, string action)
        {
            isInputBlocked = true;
            pendingAction = action;
            actionTimer.Interval = delayMs;
            actionTimer.Start();
        }

        private void ActionTimer_Tick(object sender, EventArgs e)
        {
            actionTimer.Stop();

            if (pendingAction == "LevelUp")
            {
                
                int passedLevel = currentLevel;
                currentLevel++;
                mistakesInLevel = 0;
                LevelLogicCheck();

                
                gameArea.Controls.Clear();
                lblGreeting.Text = ""; 
                this.Update();       

               
                string msg = $"恭喜通過第 {passedLevel} 層！\n目前剩餘血量：{lives}";
                MessageBox.Show(msg, "Level Up!", MessageBoxButtons.OK, MessageBoxIcon.Information);

              
                InitLevel(true);
            }
            else if (pendingAction == "MistakeMax")
            {
                lives--;
                mistakesInLevel = 0;
                if (lives <= 0)
                {
                    ShowGameOver();
                }
                else
                {
                    
                    gameArea.Controls.Clear();
                    this.Update();
                    MessageBox.Show("扣除一條命！重試本關。", "失誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    InitLevel(true);
                }
            }
        }
        private void UpdateTimerDisplay()
        {
            if (memorizeTimeLeft > 0)
            {
                
                lblTimer.Text = $"記憶時間\n{(memorizeTimeLeft / 1000.0):0.0} 秒";

               
                if (memorizeTimeLeft <= 1000)
                {
                    lblTimer.ForeColor = Color.OrangeRed;
                }
            }
        }

        // --- 點擊與遊戲邏輯 ---

        private void OnTileClick(object sender, EventArgs e)
        {
            if (isInputBlocked) return;

            Button clicked = (Button)sender;
            if (clicked.BackgroundImage == imgSuccess || clicked.BackColor == Color.Red) return;

            if (clicked.Tag?.ToString() == "Correct")
            {
                // 播放正確音效
                PlaySoundSafe(sndCorrect);

                clicked.BackgroundImage = imgSuccess;
                userSelectionCount++;

                // 顯示隨機馬年吉祥話
                lblGreeting.Text = horseGreetings[rng.Next(horseGreetings.Length)];

                if (userSelectionCount == activeSquares)
                {
                    TriggerActionDelay(50, "LevelUp"); // 升級前的延遲
                }
            }
            else
            {
                // 播放錯誤音效
                //  同步把所有狀態的底色都換成紅色
                clicked.BackColor = Color.Red;
                clicked.FlatAppearance.MouseOverBackColor = Color.Red; // 滑鼠停留在上面的顏色
                clicked.FlatAppearance.MouseDownBackColor = Color.Red; // 滑鼠按著不放的顏色

                //  移除圖片，瞬間露出底下的紅色
                clicked.BackgroundImage = null;
                clicked.Update();

                // 播放錯誤音效
                PlaySoundSafe(sndWrong);

                mistakesInLevel++;
                UpdateUIInfo();

                if (mistakesInLevel >= 3)
                {
                    TriggerActionDelay(200, "MistakeMax");
                }
            }
        }

        private void LevelLogicCheck()
        {
            activeSquares++;
            if (currentLevel % 3 == 0) gridSize++;
        }

        private void ShowGameOver()
        {
            gameEndTime = DateTime.Now;
            var manager = new LeaderboardManager();
            TimeSpan duration = gameEndTime - gameStartTime;
            string report = "=== 遊戲結束 ===\n\n" +
                            $"最終等級: {currentLevel}\n" +
                            $"遊戲日期: {gameStartTime:yyyy/MM/dd}\n" +
                            $"開始時間: {gameStartTime:HH:mm:ss}\n" +
                            $"結束時間: {gameEndTime:HH:mm:ss}\n" +
                            $"總遊玩時長: {Math.Floor(duration.TotalMinutes)}分 {duration.Seconds}秒";
            MessageBox.Show(report, "遊戲報告", MessageBoxButtons.OK, MessageBoxIcon.Information);
            // 取得玩家姓名
            string playerName = Microsoft.VisualBasic.Interaction.InputBox("紀錄達成", "挑戰結束！請輸入您的英雄大名：");
            if (string.IsNullOrEmpty(playerName)) playerName = "無名英雄";

            var newRecord = new ScoreRecord
            {
                PlayerName = playerName,
                Level = currentLevel,
                TotalSeconds = (gameEndTime - gameStartTime).TotalSeconds,
                Date = DateTime.Now
            };

           
            int rank = manager.AddScore(newRecord);

            //立即重新刷新右側常駐排行榜文字
            RefreshSidebarLeaderboard();

            // 根據排名給予回饋
            if (rank <= 3) // 前三名：大慶祝
            {
                PlaySoundSafe(sndCelebrate); // 播放慶祝音效
                StartCelebration();          // 啟動彩帶特效
                MessageBox.Show($"✨ 太強了！您獲得了第 {rank} 名！ ✨", "傳奇誕生", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
            else if (rank <= 10) // 4~10名：小慶祝
            {
                PlaySoundSafe(sndCelebrate);
                MessageBox.Show($"恭喜！您成功擠進排行榜第 {rank} 名！", "榮登榜單");
            }

            // 重置 UI 狀態回到起始畫面
            gameArea.Controls.Clear();
            lblGreeting.Text = "";
            btnStart.Visible = true;
        }

        private void ResetFullGame()
        {
            gridSize = 3;
            activeSquares = 3;
            currentLevel = 1;
            lives = 3;
            mistakesInLevel = 0;

            // 重置時間
            gameStartTime = DateTime.Now;
            InitLevel();
        }

        // --- 輔助與視窗功能 ---

        private void MemoryGame_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                ToggleWindowMode();
            }
        }
        //全螢幕切換
        private void ToggleWindowMode()
        {
            isFullScreen = !isFullScreen;

            if (isFullScreen)
            {
                this.FormBorderStyle = FormBorderStyle.None;
                this.WindowState = FormWindowState.Maximized;
            }
            else
            {
                this.FormBorderStyle = FormBorderStyle.Sizable;
                this.WindowState = FormWindowState.Normal;
                this.ClientSize = new Size(1600, 900);
                this.CenterToScreen();
            }
        }
        private void StartCelebration()
        {
            celebrationTicks = 0;
            celebrationTimer = new Timer { Interval = 50 }; // 每 50ms 更新一次
            celebrationTimer.Tick += (s, e) => {
                // 隨機產生彩色小紙片
                Panel p = new Panel
                {
                    Size = new Size(15, 15),
                    BackColor = Color.FromArgb(rng.Next(256), rng.Next(256), rng.Next(256)),
                    Location = new Point(rng.Next(this.Width), -20)
                };
                this.Controls.Add(p);
                p.BringToFront();
                confettiList.Add(p);

                // 讓所有紙片往下掉
                for (int i = confettiList.Count - 1; i >= 0; i--)
                {
                    confettiList[i].Top += 15;
                    if (confettiList[i].Top > this.Height)
                    {
                        this.Controls.Remove(confettiList[i]);
                        confettiList.RemoveAt(i);
                    }
                }

                celebrationTicks++;
                if (celebrationTicks > 60)
                { // 動畫持續約 3 秒 (60 * 50ms)
                    celebrationTimer.Stop();
                    // 清理殘留紙片
                    foreach (var cp in confettiList) this.Controls.Remove(cp);
                    confettiList.Clear();
                }
            };
            celebrationTimer.Start();
        }
        // 安全播放音效的方法，避免因找不到檔案造成程式崩潰
        private void PlaySoundSafe(SoundPlayer player)
        {
            try
            {
                player.Play();
            }
            catch (Exception ex)
            {
                Console.WriteLine("音效播放失敗: " + ex.Message);
            }
        }
        // 更新右側排行榜的方法
        private void RefreshSidebarLeaderboard()
        {
            var manager = new LeaderboardManager();
            var scores = manager.LoadScores();

            string boardText = "🏆 排行榜 🏆\n\n";
            for (int i = 0; i < scores.Count; i++)
            {
                string medal = (i == 0) ? "🥇 " : (i == 1) ? "🥈 " : (i == 2) ? "🥉 " : $"{i + 1}. ";
                boardText += $"{medal}{scores[i].PlayerName}\n   Lv.{scores[i].Level} ({scores[i].FormattedTime})\n\n";
            }

            if (scores.Count == 0) boardText += "尚無紀錄";

            lblSidebarLeaderboard.Text = boardText;
        }


    }
}