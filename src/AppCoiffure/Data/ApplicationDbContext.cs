using AppCoiffure.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AppCoiffure.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<Utilisateur>(options)
{
    public DbSet<Reservation> Reservation { get; set; }
    public DbSet<Produit> Produit { get; set; }
    public DbSet<Stock> Stock { get; set; }
    public DbSet<Employe> Employe { get; set; }
    public DbSet<Service> Service { get; set; }
    public DbSet<Post> Post { get; set; }
    public DbSet<Commentaire> Commentaire { get; set; }
    public DbSet<Client> Client { get; set; }
    public DbSet<Message> Message { get; set; }
}
