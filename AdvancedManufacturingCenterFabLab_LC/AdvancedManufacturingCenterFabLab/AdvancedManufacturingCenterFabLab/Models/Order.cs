using AdvancedManufacturingCenterFabLab.Data;
using System;

namespace AdvancedManufacturingCenterFabLab.Models
{
    public class Order
{
    public int ID { get; set; }

    public int? UserID { get; set; }         // مفتاح أجنبي واحد
    public User? User { get; set; }

    public string? Organization_Name { get; set; }
    public string? Department { get; set; }
    public string? College { get; set; }
    public string? CR_Num { get; set; }
    public string? CR_File { get; set; }
    public string? Tax_Num { get; set; }
    public string? Tax_File { get; set; }
    public string? National_Address { get; set; }
    public string? National_Address_File { get; set; }
    public string? Transfer_File { get; set; }
    public string? Service_Type { get; set; }
    public string? ServiceDetails { get; set; }
    public DateTime? Proposed_Date { get; set; }
    public string? Description { get; set; }
    public string? Files { get; set; }
    public string? Attachments { get; set; }
    public DateTime? Submit_Date { get; set; }
    public string? ReviewerStage { get; set; }
    public decimal? Price { get; set; }
    public string? Status { get; set; }
    public string? Decision { get; set; }
    public string? Reason { get; set; }
    public string? Invoice { get; set; }
    public string? SupervisorName { get; set; }
    public DateTime? SupervisionDate { get; set; }
    public string? ProductionTechName { get; set; }
    public DateTime? ProductionDate { get; set; }
    public string? TechnicalManagerName { get; set; }
    public DateTime? TechnicalDecisionDate { get; set; }
    public string? AccreditationCommitteeName { get; set; }
    public DateTime? AccreditationDate { get; set; }


    }
}
