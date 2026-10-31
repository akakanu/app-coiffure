using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace AppCoiffure.Models
{
    public class Post
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Key]
        public int PostId { get; set; }
        public string Titre { get; set; }
        public string Image { get; set; }
        public string Commentaire { get; set; }
        public DateTime DateCreation { get; set; }
        [ForeignKey("EmployeId")]
        public virtual Employe Employe { get; set; }
        [ForeignKey("ClientId")]
        public virtual Client Client { get; set; }
        [NotMapped]
        public IFormFile File { get; set; }

        /// <summary>Compte qui a publié la photo : seul lui (ou le personnel) peut la supprimer.</summary>
        [MaxLength(255)]
        public string AuteurId { get; set; }
        [ForeignKey(nameof(AuteurId))]
        public virtual Utilisateur Auteur { get; set; }

        public Post()
        {
            DateCreation = DateTime.Now;
        }
    }
}
