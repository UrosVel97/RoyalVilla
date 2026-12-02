using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoyalVIlla.DTO;
using RoyalVillaWeb.Services.IServices;

namespace RoyalVillaWeb.Controllers
{
    [Authorize]
    public class VillaController : Controller
    {
        private readonly IVillaService _villaService;
        private readonly IMapper _mapper;

        public VillaController(IVillaService villaService, IMapper mapper)
        {
            _villaService = villaService;
            _mapper = mapper;
        }

        public async Task<IActionResult> Index()
        {
            var response = await _villaService.GetAllAsync();
            if (response is { Success: true, Data: not null })
            {
                return View(response.Data);
            }

            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return View("CatalogUnavailable");
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VillaCreateDTO model)
        {
            if (ModelState.IsValid)
            {
                var response = await _villaService.CreateAsync(model);
                if (response != null && response.Success)
                {
                    TempData["success"] = "Villa created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    TempData["error"] = "Error occurred while creating villa.";
                }
            }
            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id)
        {
            var response = await _villaService.GetAsync(id);
            if (response != null && response.Success && response.Data != null)
            {
                var villaUpdateDto = _mapper.Map<VillaUpdateDTO>(response.Data);
                return View(villaUpdateDto);
            }
            TempData["error"] = "Villa not found.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(VillaUpdateDTO model)
        {
            if (ModelState.IsValid)
            {
                var response = await _villaService.UpdateAsync(model);
                if (response != null && response.Success)
                {
                    TempData["success"] = "Villa updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    TempData["error"] = "Error occurred while updating villa.";
                }
            }
            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var villa = await _villaService.GetAsync(id);
            if (villa != null && villa.Success && villa.Data != null)
            {
                return View(villa.Data);
            }
            TempData["error"] = "Villa not found.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(VillaDTO villa)
        {
            var response = await _villaService.DeleteAsync(villa.Id);
            if (response != null && response.Success)
            {
                TempData["success"] = "Villa deleted successfully!";
            }
            else
            {
                TempData["error"] = "Error occurred while deleting villa.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
