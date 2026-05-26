using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace game_project
{
    public class ScoreRecord
    {
        public string PlayerName { get; set; }
        public int Level { get; set; }
        public double TotalSeconds { get; set; }
        public DateTime Date { get; set; }

        // 格式化顯示時間用
        public string FormattedTime => $"{(int)TotalSeconds / 60}分 {(int)TotalSeconds % 60}秒";
    }
}
