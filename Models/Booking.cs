using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity; // 加在最上面

namespace FlixNow.Models
{
    public class Booking
    {
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User User { get; set; } // 用你自定义的User类
        [Required]
        public int MovieId { get; set; }

        [ForeignKey("MovieId")]
        public Movie Movie { get; set; }

        [Required]
        public int ShowtimeId { get; set; }

        [ForeignKey("ShowtimeId")]
        public Showtime Showtime { get; set; }

        [Required]
        [StringLength(100)]
        public string SeatNumbers { get; set; }

        [Required]
        [Range(0, 999)]
        [Column(TypeName = "decimal(18,2)")] // 新增这一行
        public decimal TotalPrice { get; set; }

        public DateTime BookingTime { get; set; } = DateTime.Now;
    }
 }
