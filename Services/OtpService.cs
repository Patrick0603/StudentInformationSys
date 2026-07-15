using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;
using System.Security.Cryptography;

namespace StudentInformationSys.Services
{
    public class OtpService
    {
        private readonly ApplicationDbContext _context;

        public OtpService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<string> GenerateOtpAsync(string userId, string email)
        {
            // Remove unused OTPs
            var oldOtps = await _context.EmailOTPs
                .Where(x => x.UserId == userId && !x.IsUsed)
                .ToListAsync();

            if (oldOtps.Any())
            {
                _context.EmailOTPs.RemoveRange(oldOtps);
            }

            var otp = RandomNumberGenerator.GetInt32(100000, 999999).ToString();

            _context.EmailOTPs.Add(new EmailOTP
            {
                UserId = userId,
                Email = email,
                OTP = otp,
                ExpiryTime = DateTime.Now.AddMinutes(5),
                IsUsed = false,
                CreatedDate = DateTime.Now
            });

            await _context.SaveChangesAsync();

            return otp;
        }

        public async Task<bool> VerifyOtpAsync(string userId, string otp)
        {
            var record = await _context.EmailOTPs.FirstOrDefaultAsync(x =>
                x.UserId == userId &&
                x.OTP == otp &&
                !x.IsUsed);

            if (record == null)
                return false;

            if (record.ExpiryTime < DateTime.Now)
                return false;

            record.IsUsed = true;

            await _context.SaveChangesAsync();

            return true;
        }
    }
}