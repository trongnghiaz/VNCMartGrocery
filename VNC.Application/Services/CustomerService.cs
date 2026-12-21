using Microsoft.EntityFrameworkCore;
using VNC.Application.Interfaces;
using VNC.Application.Models.Customers;
using VNC.Domain.Entities;

namespace VNC.Application.Services
{
    public class CustomerService : ICustomerService
    {
        private readonly IAppDbContext _context;

        public CustomerService(IAppDbContext context)
        {
            _context = context;
        }

        public async Task<CustomerProfileDto?> GetProfileAsync(int customerId)
        {
            var customer = await _context.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CustomerId == customerId && c.IsActive);

            return customer == null ? null : MapToProfileDto(customer);
        }

        public async Task<CustomerProfileDto?> UpdateProfileAsync(int customerId, UpdateCustomerProfileRequest request)
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.CustomerId == customerId && c.IsActive);

            if (customer == null)
            {
                return null;
            }

            customer.FullName = string.IsNullOrWhiteSpace(request.FullName) ? null : request.FullName.Trim();
            customer.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
            customer.Gender = string.IsNullOrWhiteSpace(request.Gender) ? null : request.Gender.Trim();
            customer.DateOfBirth = request.DateOfBirth;

            await _context.SaveChangesAsync();

            return MapToProfileDto(customer);
        }

        public async Task<List<CustomerAddressDto>> GetAddressesAsync(int customerId)
        {
            var addresses = await _context.CustomerAddresses
                .AsNoTracking()
                .Where(a => a.CustomerId == customerId)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.AddressId)
                .ToListAsync();

            return addresses.Select(MapToAddressDto).ToList();
        }

        public async Task<CustomerAddressDto> CreateAddressAsync(int customerId, SaveCustomerAddressRequest request)
        {
            var existingAddresses = await _context.CustomerAddresses
                .Where(a => a.CustomerId == customerId)
                .ToListAsync();

            var shouldBeDefault = request.IsDefault || existingAddresses.Count == 0;
            if (shouldBeDefault)
            {
                foreach (var addr in existingAddresses.Where(a => a.IsDefault))
                {
                    addr.IsDefault = false;
                }
            }

            var newAddress = new CustomerAddress
            {
                CustomerId = customerId,
                ReceiverName = request.ReceiverName.Trim(),
                ReceiverPhone = request.ReceiverPhone.Trim(),
                SpecificAddress = request.SpecificAddress.Trim(),
                Wards = request.Wards.Trim(),
                District = request.District.Trim(),
                Province = request.Province.Trim(),
                IsDefault = shouldBeDefault
            };

            _context.CustomerAddresses.Add(newAddress);
            await _context.SaveChangesAsync();

            return MapToAddressDto(newAddress);
        }

        public async Task<CustomerAddressDto?> UpdateAddressAsync(int customerId, int addressId, SaveCustomerAddressRequest request)
        {
            var addresses = await _context.CustomerAddresses
                .Where(a => a.CustomerId == customerId)
                .ToListAsync();

            var address = addresses.FirstOrDefault(a => a.AddressId == addressId);
            if (address == null)
            {
                return null;
            }

            if (request.IsDefault)
            {
                foreach (var addr in addresses.Where(a => a.AddressId != addressId && a.IsDefault))
                {
                    addr.IsDefault = false;
                }
                address.IsDefault = true;
            }
            else if (address.IsDefault && addresses.Count > 1)
            {
                // Giữ ít nhất một địa chỉ mặc định nếu vẫn còn địa chỉ khác
                var fallback = addresses.First(a => a.AddressId != addressId);
                fallback.IsDefault = true;
                address.IsDefault = false;
            }

            address.ReceiverName = request.ReceiverName.Trim();
            address.ReceiverPhone = request.ReceiverPhone.Trim();
            address.SpecificAddress = request.SpecificAddress.Trim();
            address.Wards = request.Wards.Trim();
            address.District = request.District.Trim();
            address.Province = request.Province.Trim();

            await _context.SaveChangesAsync();

            return MapToAddressDto(address);
        }

        public async Task<bool> DeleteAddressAsync(int customerId, int addressId)
        {
            var addresses = await _context.CustomerAddresses
                .Where(a => a.CustomerId == customerId)
                .ToListAsync();

            var address = addresses.FirstOrDefault(a => a.AddressId == addressId);
            if (address == null)
            {
                return false;
            }

            var wasDefault = address.IsDefault;
            _context.CustomerAddresses.Remove(address);

            if (wasDefault)
            {
                var nextDefault = addresses
                    .Where(a => a.AddressId != addressId)
                    .OrderByDescending(a => a.AddressId)
                    .FirstOrDefault();

                if (nextDefault != null)
                {
                    nextDefault.IsDefault = true;
                }
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<CustomerAddressDto?> SetDefaultAddressAsync(int customerId, int addressId)
        {
            var addresses = await _context.CustomerAddresses
                .Where(a => a.CustomerId == customerId)
                .ToListAsync();

            var target = addresses.FirstOrDefault(a => a.AddressId == addressId);
            if (target == null)
            {
                return null;
            }

            foreach (var addr in addresses)
            {
                addr.IsDefault = addr.AddressId == addressId;
            }

            await _context.SaveChangesAsync();
            return MapToAddressDto(target);
        }

        private static CustomerProfileDto MapToProfileDto(Customer customer) => new()
        {
            CustomerId = customer.CustomerId,
            PhoneNumber = customer.PhoneNumber,
            FullName = customer.FullName,
            Email = customer.Email,
            Gender = customer.Gender,
            DateOfBirth = customer.DateOfBirth,
            CreatedAt = customer.CreatedAt
        };

        private static CustomerAddressDto MapToAddressDto(CustomerAddress address) => new()
        {
            AddressId = address.AddressId,
            CustomerId = address.CustomerId,
            ReceiverName = address.ReceiverName,
            ReceiverPhone = address.ReceiverPhone,
            SpecificAddress = address.SpecificAddress,
            Wards = address.Wards,
            District = address.District,
            Province = address.Province,
            IsDefault = address.IsDefault
        };
    }
}
