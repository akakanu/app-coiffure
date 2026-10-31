using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace AppCoiffure.Models
{
    public class Service
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Key]
        public int ServiceId { get; set; }
        [Required]
        public string Type { get; set; }
        [Required]
        public string Nom { get; set; }
        [Required]
        public decimal Prix { get; set; }
        public int Duree { get; set; }
        [ForeignKey("IdResService")]
        public int IdResService { get; set; }
    }
}
