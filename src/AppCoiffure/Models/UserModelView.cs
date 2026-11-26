using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AppCoiffure.Models
{
    public class UserModelView
    {
        public List<Reservation> Reservations { get; set; }
        public List<Message> Messages { get; set; }

    }
}
