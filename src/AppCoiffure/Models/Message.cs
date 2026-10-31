using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace AppCoiffure.Models
{
    public class Message
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Key]
        public int Id { get; set; }
        [Required]
        public DateTime Date { get; set; }
        public string Contenu { get; set; }
        
        [ForeignKey("EmployeRefId")]
        public virtual Utilisateur Employe { get; set; }

        [ForeignKey("ClientRefId")]
        public virtual Utilisateur Client { get; set; }
    }
}
