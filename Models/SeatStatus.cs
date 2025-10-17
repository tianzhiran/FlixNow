using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FlixNow.Models
{
    public class SeatStatus
    {
        public int Id { get; set; }   // 主键

        [Required]
        public int ShowtimeId { get; set; }   // 外键，指向 ShowTime

        [ForeignKey("ShowtimeId")]
        public Showtime Showtime { get; set; } // 导航属性

        [Required]
        public int Row { get; set; }     // 行号（比如1~8）

        [Required]
        public int Column { get; set; }  // 列号（比如1~8）

        [Required]
        public bool IsBooked { get; set; }    // 是否被预定
    }
}