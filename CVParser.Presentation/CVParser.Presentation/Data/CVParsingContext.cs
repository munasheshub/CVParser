using CVParser.Presentation.Models;
using Microsoft.EntityFrameworkCore;


public class CVParsingContext : DbContext
{
    public CVParsingContext(DbContextOptions<CVParsingContext> options) 
        : base(options) { }

    public DbSet<CVDocument> CVDocuments { get; set; }
    public DbSet<ParsedCV> ParsedCVs { get; set; }
    public DbSet<CVCategory> CVCategories { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Seed initial categories
        modelBuilder.Entity<CVCategory>().HasData(
            new CVCategory { Id = Guid.NewGuid(), Name = "Personal Information", IsSystemDefined = true, Keywords = new List<string> { "name", "email", "phone", "address" } },
            new CVCategory { Id = Guid.NewGuid(), Name = "Education", IsSystemDefined = true, Keywords = new List<string> { "education", "degree", "university", "college", "school" } },
            new CVCategory { Id = Guid.NewGuid(), Name = "Work Experience", IsSystemDefined = true, Keywords = new List<string> { "experience", "employment", "work", "career" } },
            new CVCategory { Id = Guid.NewGuid(), Name = "Skills", IsSystemDefined = true, Keywords = new List<string> { "skills", "competencies", "expertise", "proficiency" } },
            new CVCategory { Id = Guid.NewGuid(), Name = "Languages", IsSystemDefined = true, Keywords = new List<string> { "languages", "linguistic" } },
            new CVCategory { Id = Guid.NewGuid(), Name = "Certifications", IsSystemDefined = true, Keywords = new List<string> { "certifications", "certificates", "credentials" } },
            new CVCategory { Id = Guid.NewGuid(), Name = "Projects", IsSystemDefined = true, Keywords = new List<string> { "projects", "portfolio" } },
            new CVCategory { Id = Guid.NewGuid(), Name = "Publications", IsSystemDefined = true, Keywords = new List<string> { "publications", "papers", "research" } },
            new CVCategory { Id = Guid.NewGuid(), Name = "Awards", IsSystemDefined = true, Keywords = new List<string> { "awards", "honors", "achievements" } },
            new CVCategory { Id = Guid.NewGuid(), Name = "Volunteer Work", IsSystemDefined = true, Keywords = new List<string> { "volunteer", "community service" } },
            new CVCategory { Id = Guid.NewGuid(), Name = "Hobbies & Interests", IsSystemDefined = true, Keywords = new List<string> { "hobbies", "interests", "activities" } },
            new CVCategory { Id = Guid.NewGuid(), Name = "References", IsSystemDefined = true, Keywords = new List<string> { "references", "referees" } }
        );
    }
}