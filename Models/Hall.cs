using System.ComponentModel.DataAnnotations;

namespace FlixNow.Models
{
    public class Hall
    {
        public int Id { get; set; }
        [Required]
        public string Name { get; set; }
        [Required]
        public int RowCount { get; set; }
        [Required]
        public int ColumnCount { get; set; }
    }
}
