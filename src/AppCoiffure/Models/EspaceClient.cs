using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace AppCoiffure.Models
{
    public class EspaceClient
    {
        public int ColumnCount { get; set; }
        public List<Commentaire> Commentaires { get; set; }
        public List<Reservation> Reservations { get; set; }
        public List<Post> Posts { get; set; }
        public EspaceClient()
        {
            Commentaires = new List<Commentaire>();
            Reservations = new List<Reservation>();
            Posts = new List<Post>();
        }
    }
}
