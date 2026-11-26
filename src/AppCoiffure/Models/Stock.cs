using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace AppCoiffure.Models
{
    public class Stock
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Key]
        public int Id { get; set; }
        [Required]
        public DateTime DernierConsulte { get; set; }
        public decimal QuantiteStock { get; set; }
        public string ConsultePar { get; set; }
        [ForeignKey("IdEmployeStock")]
        public int IdEmployeStock { get; set; }
    }
}
