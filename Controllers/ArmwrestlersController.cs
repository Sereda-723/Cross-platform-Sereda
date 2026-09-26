using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using ArmWrestlingSereda.Data;
using ArmWrestlingSereda.Models;

namespace ArmWrestlingSereda.Controllers
{
    public class ArmwrestlersController : Controller
    {
        private readonly ArmWrestlingSeredaContext _context;

        public ArmwrestlersController(ArmWrestlingSeredaContext context)
        {
            _context = context;
        }

        // GET: Armwrestlers
        public async Task<IActionResult> Index()
        {
            return View(await _context.Armwrestler.ToListAsync());
        }

        // GET: Armwrestlers/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var armwrestler = await _context.Armwrestler
                .FirstOrDefaultAsync(m => m.Id == id);
            if (armwrestler == null)
            {
                return NotFound();
            }

            return View(armwrestler);
        }

        // GET: Armwrestlers/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Armwrestlers/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,Country,Age,Weight,Wins,PreferredArm")] Armwrestler armwrestler)
        {
            if (ModelState.IsValid)
            {
                _context.Add(armwrestler);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(armwrestler);
        }

        // GET: Armwrestlers/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var armwrestler = await _context.Armwrestler.FindAsync(id);
            if (armwrestler == null)
            {
                return NotFound();
            }
            return View(armwrestler);
        }

        // POST: Armwrestlers/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Country,Age,Weight,Wins,PreferredArm")] Armwrestler armwrestler)
        {
            if (id != armwrestler.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(armwrestler);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ArmwrestlerExists(armwrestler.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(armwrestler);
        }

        // GET: Armwrestlers/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var armwrestler = await _context.Armwrestler
                .FirstOrDefaultAsync(m => m.Id == id);
            if (armwrestler == null)
            {
                return NotFound();
            }

            return View(armwrestler);
        }

        // POST: Armwrestlers/Delete/5
        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var armwrestler = await _context.Armwrestler.FindAsync(id);
            if (await _context.Participations.AnyAsync(p => p.ArmwrestlerId == id))
            {
                return Conflict("Сначала удалите участия спортсмена.");
            }
            if (armwrestler != null)
            {
                _context.Armwrestler.Remove(armwrestler);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ArmwrestlerExists(int id)
        {
            return _context.Armwrestler.Any(e => e.Id == id);
        }
    }
}
