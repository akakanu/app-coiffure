using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace AppCoiffure.Models
{
    public class EmployeView
    {
        [Required(ErrorMessage = "Ce champ est requis.")]
        public string Identifiant { get; set; }
        [Required(ErrorMessage = "Ce champ est requis.")]
        public string Nom { get; set; }
        [Required(ErrorMessage = "Ce champ est requis.")]
        public string Prenom { get; set; }
        public string Fonction { get; set; }
        
        [Required(ErrorMessage = "Ce champ est requis.")]
        [StringLength(100, ErrorMessage = "Le {0} doit être entre {2} et {1} caractères de long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Mot de passe")]
        public string MotDePasseTemporaire { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Confirmation")]
        [Compare("MotDePasseTemporaire", ErrorMessage = "Le mot de passe et la confirmation ne sont pas identique.")]
        public string MotDePasseTemporaireConfirmation { get; set; }
    }
}
