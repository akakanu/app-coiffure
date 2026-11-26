using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace AppCoiffure.Models
{
    public class Commentaire
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Key]
        public int Id { get; set; }
        [Required]
        public string Description { get; set; }
        public int IdPostComm { get; set; }
        [ForeignKey("ClientId")]
        public virtual Client Client { get; set; }
        public DateTime DateCreation { get; set; }

        /// <summary>Compte qui a écrit le commentaire : seul lui (ou le personnel) peut le modifier ou le supprimer.</summary>
        [MaxLength(255)]
        public string AuteurId { get; set; }
        [ForeignKey(nameof(AuteurId))]
        public virtual Utilisateur Auteur { get; set; }

        public Commentaire()
        {
            DateCreation = DateTime.Now;
        }
        public Commentaire(int id) : this()
        {
            Id = id;
        }

        public override bool Equals(object obj)
        {
            return obj is Commentaire commentaire &&
                   Id == commentaire.Id;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Id);
        }

        public static bool operator ==(Commentaire left, Commentaire right)
        {
            return EqualityComparer<Commentaire>.Default.Equals(left, right);
        }

        public static bool operator !=(Commentaire left, Commentaire right)
        {
            return !(left == right);
        }
    }
}
