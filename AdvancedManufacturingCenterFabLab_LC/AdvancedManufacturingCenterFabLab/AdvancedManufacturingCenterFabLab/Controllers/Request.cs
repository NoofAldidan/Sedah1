using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AdvancedManufacturingCenterFabLab.Models;
using System.Linq;
using AdvancedManufacturingCenterFabLab.Data;

namespace AdvancedManufacturingCenterFabLab.Controllers
{
    public class RequestController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RequestController(ApplicationDbContext context)
        {
            _context = context;
        }
        public IActionResult CreateRequest1()
        {
            return View();
        }
        public IActionResult CreateRequest()
        {
            return View();
        }

        public IActionResult MyRequests()
        {
            return View();
        }

        //public IActionResult ViewRequest(int id)
        //{
        //    var request = _context.Requests
        //        .Include(r => r.Products)
        //        .FirstOrDefault(r => r.Id == id);

        //    if (request == null)
        //    {
        //        return NotFound();
        //    }

        //    return View(request);
        //}

        public IActionResult EditRequest()
        {
            return View();
        }

        public IActionResult RequestsList()
        {
            return View();
        }
    }
}
