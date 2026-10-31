using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace AppCoiffure.Models
{
    public class Reservation
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Key]
        public int ReservationId { get; set; }
        [Required]
        public DateTime Date { get; set; }
        public DateTime Heure { get; set; }
        public string Description { get; set; }
        public virtual Service Service { get; set; }


        public Reservation()
        {
            Date = DateTime.Now;
            Heure = DateTime.Now;
        }


        public string IdEmploye { get; set; }

        [ForeignKey("ClientRefId")]
        public virtual Utilisateur Client { get; set; }
        [ForeignKey("EmployeRefId")]
        public virtual Utilisateur Employe { get; set; }
    }
}
