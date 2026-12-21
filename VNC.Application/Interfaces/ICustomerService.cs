using VNC.Application.Models.Customers;

namespace VNC.Application.Interfaces
{
    public interface ICustomerService
    {
        Task<CustomerProfileDto?> GetProfileAsync(int customerId);
        Task<CustomerProfileDto?> UpdateProfileAsync(int customerId, UpdateCustomerProfileRequest request);

        Task<List<CustomerAddressDto>> GetAddressesAsync(int customerId);
        Task<CustomerAddressDto> CreateAddressAsync(int customerId, SaveCustomerAddressRequest request);
        Task<CustomerAddressDto?> UpdateAddressAsync(int customerId, int addressId, SaveCustomerAddressRequest request);
        Task<bool> DeleteAddressAsync(int customerId, int addressId);
        Task<CustomerAddressDto?> SetDefaultAddressAsync(int customerId, int addressId);
    }
}
