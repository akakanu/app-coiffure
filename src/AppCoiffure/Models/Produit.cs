using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace AppCoiffure.Models
{
    public class Produit
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Key]
        public int Id { get; set; }
        [Required]
        public string Nom { get; set; }
        [Required]
        [Column(TypeName = "decimal(25, 2)")]
        public decimal Prix { get; set; }
        [Required]
        public string Type { get; set; }
        public int Quantite { get; set; }
        public string Description { get; set; }
        [ForeignKey("IdStock")]
        public int IdStock { get; set; }
    }
}
