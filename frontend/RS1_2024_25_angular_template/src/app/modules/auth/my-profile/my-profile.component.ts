import { Component, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import {
  trigger,
  transition,
  style,
  animate,
} from '@angular/animations';


interface UserImage {
  userImageID: number;
  accountID: number;
  imageID: number;
  image: {
    imageID: number;
    imagePath: string;
  };
}

interface UserProfile {
  accountID: number;
  username: string;
  email: string;
  firstName: string;
  lastName: string;
  phone: string;
  genderID: number;
  cityID: number;
  userImages: {
    image: {
      imagePath: string;
    }
  }[];
  isUser: boolean;
  isAdministrator: boolean;
  isOwner: boolean;
}

interface UserUpdateRequest {
  accountID: number;
  username: string;
  email: string;
  firstName: string;
  lastName: string;
  phone: string;
  genderID: number;
  cityID: number;
  imagePath?: string;
}

interface Reservation {
  reservationID: number;
  accountID: number;
  apartmentId: number;
  startDate: string;
  endDate: string;
  status: boolean;
}

interface ReservationDTO {
  reservationID: number;
  accountID: number;
  apartmentId: number;
  startDate: string;
  endDate: string;
  status: boolean;
  username?: string;
  email?: string;
  firstName?: string;
  lastName?: string;
  apartmentName?: string;
  cityName?: string;
}

interface Apartment {
  apartmentId: number;
  name: string;
  cityName: string;
  adress: string;
  cityId?: number;
  city?: {
    name: string;
    id: number;
  };
  pricePerNight: number;
}

interface Travel {
  reservationID: number;
  startDate: string;
  endDate: string;
  duration: number;
  apartment: Apartment;
}

interface Payment {
  reservationID: number;
  amount: number;
  date: string;
  status: string;
  apartmentName: string;
  pricePerNight: number;
  nights: number;
}

interface Review {
  id: number;
  apartmentId: number;
  accountID: any;
  rating: number;
  comment: string;
  dateCreated: string;
  apartment?: {
    name: string;
    cityName: string;
    adress: string;
    image?: string;
  }
}

interface ApartmentDetails extends Apartment {
  country: string;
  hostName: string;
  description?: string;
  pricePerNight: number;
}

@Component({
  selector: 'app-my-profile',
  standalone: false,
  templateUrl: './my-profile.component.html',
  styleUrl: './my-profile.component.css',
  animations: [
    trigger('fadeAnimation', [
      transition(':enter', [
        style({ opacity: 0 }),
        animate('400ms ease-in', style({ opacity: 1 }))
      ]),
      transition(':leave', [
        animate('300ms ease-out', style({ opacity: 0 }))
      ])
    ])
  ]

})
export class MyProfileComponent implements OnInit {
  selectedMenuItem: string = 'Edit Profile';
  public apiUrl = 'http://localhost:8000';
  profileImageUrl: string = this.apiUrl + '/images/default.jpg';
  isImageLoading: boolean = false;
  selectedFile: File | null = null;
  profileForm: FormGroup;
  isLoading: boolean = false;
  errorMessage: string | null = null;
  successMessage: string | null = null;

  travels: Travel[] = [];

  bookings: Reservation[] = [];

  totalSpent: number = 0;
  upcomingPayments: number = 0;
  payments: Payment[] = [];

  reviews: Review[] = [];

  selectedBooking: any = null;
  isModalOpen: boolean = false;
  apartmentDetails: any = null;

  reservations: ReservationDTO[] = [];
  filteredReservations: ReservationDTO[] = [];
  reservationForm: FormGroup;
  filterForm: FormGroup;
  isReservationModalOpen: boolean = false;
  isEditMode: boolean = false;
  editingReservationId: number | null = null;
  apartments: Apartment[] = [];
  currentUserId: number | null = null;
  filterApartmentNames: string[] = [];
  filterCityNames: string[] = [];
  editingApartmentName: string = '';
  showCancelConfirmDialog: boolean = false;

  constructor(private fb: FormBuilder, private http: HttpClient) {
    this.profileForm = this.fb.group({
      firstName: ['', Validators.required],
      lastName: ['', Validators.required],
      email: ['', [Validators.required, Validators.email]],
      phone: ['', Validators.required],
      username: ['', Validators.required],
      cityID: [''],
      genderID: ['']
    });

    this.reservationForm = this.fb.group({
      apartmentId: ['', [Validators.required, Validators.min(1)]],
      startDate: ['', Validators.required],
      endDate: ['', Validators.required]
    }, { validators: this.dateRangeValidator });

    this.filterForm = this.fb.group({
      filterApartmentName: [''],
      filterCityName: [''],
      filterStatus: [''],
      filterCheckInDate: [''],
      filterCheckOutDate: ['']
    });
  }

  dateRangeValidator(form: FormGroup) {
    const startDate = form.get('startDate')?.value;
    const endDate = form.get('endDate')?.value;

    if (startDate && endDate) {
      const start = new Date(startDate);
      const end = new Date(endDate);

      if (end <= start) {
        return { dateRangeInvalid: true };
      }

      if (start < new Date(new Date().setHours(0, 0, 0, 0))) {
        return { startDatePast: true };
      }
    }

    return null;
  }

  ngOnInit() {
    this.loadUserData();
    this.loadUserBookings();
    this.loadUserTravels();
    this.loadPayments();
    this.loadUserReviews();
    this.loadReservations();
    this.loadApartments();
    this.loadCurrentUserId();
  }

  selectMenuItem(item: string) {
    this.selectedMenuItem = item;
  }

  onImageSelected(event: any) {
    const file = event.target.files[0];
    if (file) {
      if (!file.type.startsWith('image/')) {
        this.errorMessage = 'Please select a valid image file.';
        return;
      }

      if (file.size > 5 * 1024 * 1024) {
        this.errorMessage = 'Image size should be less than 5MB.';
        return;
      }

      this.selectedFile = file;
      this.isImageLoading = true;
      this.uploadImage();
    }
  }

  uploadImage() {
    if (!this.selectedFile) return;

    const authToken = localStorage.getItem('my-auth-token');
    if (!authToken) {
      this.errorMessage = 'Authentication token not found';
      this.isImageLoading = false;
      return;
    }

    try {
      const parsedToken = JSON.parse(authToken);
      const userId = parsedToken.myAuthInfo.userId;
      const token = parsedToken.token;

      const formData = new FormData();
      formData.append('file', this.selectedFile);
      formData.append('userId', userId.toString());

      this.http.post(`${this.apiUrl}/User/UploadProfileImage`, formData, {
        headers: {
          'my-auth-token': token,
          'Accept': 'application/json'
        }
      }).subscribe({
        next: (response: any) => {
          console.log('Upload successful:', response);
          if (response.imagePath) {
            this.profileImageUrl = this.apiUrl + response.imagePath;
            this.successMessage = 'Profile image updated successfully!';
          } else {
            this.errorMessage = 'Invalid response from server';
          }
          this.isImageLoading = false;
          this.loadUserData();
        },
        error: (error) => {
          console.error('Upload error:', error);
          if (error.error) {
            console.error('Error details:', error.error);
            this.errorMessage = error.error.message || 'Failed to upload profile image. Please try again.';
          } else {
            this.errorMessage = 'Failed to upload profile image. Please try again.';
          }
          this.isImageLoading = false;
          this.loadUserData();
        }
      });
    } catch (error) {
      console.error('Error parsing auth token:', error);
      this.errorMessage = 'Invalid authentication token';
      this.isImageLoading = false;
    }
  }

  onSubmit() {
    if (this.profileForm.valid) {
      this.isLoading = true;
      const authToken = localStorage.getItem('my-auth-token');
      if (authToken) {
        const parsedToken = JSON.parse(authToken);
        const userId = parsedToken.myAuthInfo.userId;

        const updateData: UserUpdateRequest = {
          accountID: Number(userId),
          username: this.profileForm.get('username')?.value || '',
          email: this.profileForm.get('email')?.value || '',
          firstName: this.profileForm.get('firstName')?.value || '',
          lastName: this.profileForm.get('lastName')?.value || '',
          phone: this.profileForm.get('phone')?.value || '',
          genderID: Number(this.profileForm.get('genderID')?.value) || 1,
          cityID: Number(this.profileForm.get('cityID')?.value) || 1,
          imagePath: this.profileImageUrl
        };

        console.log('Sending update data:', updateData);

        this.http.put(`${this.apiUrl}/User/Update`, updateData, {
          headers: {
            'my-auth-token': parsedToken.token
          }
        }).subscribe({
          next: (response) => {
            console.log('Full response:', response);
            this.successMessage = 'Profile updated successfully!';
            this.isLoading = false;
            this.loadUserData();
          },
          error: (error) => {
            console.error('Full error:', error);
            if (error.error?.errors) {
              console.log('Validation errors:', error.error.errors);
              const errorMessages = Object.values(error.error.errors).flat();
              this.errorMessage = errorMessages.join(', ');
            } else {
              this.errorMessage = 'Failed to update profile. Please try again.';
            }
            this.isLoading = false;
          }
        });
      }
    }
  }

  resetForm() {
    this.profileForm.reset();
    this.loadUserData();
  }

  public loadUserData() {
    this.isLoading = true;
    const authToken = localStorage.getItem('my-auth-token');
    if (authToken) {
      try {
        const parsedToken = JSON.parse(authToken);
        const userId = parsedToken.myAuthInfo.userId;
        const token = parsedToken.token;

        if (!token) {
          this.errorMessage = 'Authentication token not found';
          this.isLoading = false;
          return;
        }

        console.log(' Loading user data with userId:', userId);
        console.log(' Using token:', token.substring(0, 10) + '...');

        const isOwner = parsedToken.myAuthInfo?.isOwner;
        const isAdmin = parsedToken.myAuthInfo?.isAdmin;

        let endpoint = '';
        if (isAdmin) {
          endpoint = `${this.apiUrl}/Administrator/Get/${userId}`;
        } else if (isOwner) {
          endpoint = `${this.apiUrl}/Owner/GetById/${userId}`;
        } else {
          endpoint = `${this.apiUrl}/User/Get/${userId}`;
        }



        this.http.get<UserProfile>(endpoint,  {

          headers: {
            'my-auth-token': token
          }
        }).subscribe({
          next: (userData) => {
            console.log('Loaded user data:', userData);
            this.profileForm.patchValue({
              firstName: userData.firstName,
              lastName: userData.lastName,
              email: userData.email,
              phone: userData.phone,
              username: userData.username,
              cityID: userData.cityID,
              genderID: userData.genderID
            });

            // Handle profile image
            if (userData.userImages && userData.userImages.length > 0) {
              const imagePath = userData.userImages[0].image.imagePath;
              // Check if the path is already a full URL
              if (imagePath.startsWith('http')) {
                this.profileImageUrl = imagePath;
              } else if (imagePath.startsWith('data:')) {
                // If it's a base64 string, use the default image
                this.profileImageUrl = this.apiUrl + '/images/default.jpg';
              } else {
                this.profileImageUrl = this.apiUrl + imagePath;
              }
              console.log('Profile image URL:', this.profileImageUrl);
            } else {
              this.profileImageUrl = this.apiUrl + '/images/default.jpg';
            }

            this.isLoading = false;
          },
          error: (error) => {
            console.error('Error loading user data:', error);
            this.errorMessage = 'Failed to load user data. Please try again.';
            this.isLoading = false;
          }
        });
      } catch (error) {
        console.error('Error parsing auth token:', error);
        this.errorMessage = 'Invalid authentication token';
        this.isLoading = false;
      }
    } else {
      this.errorMessage = 'No authentication token found';
      this.isLoading = false;
    }
  }

  cancelBooking(bookingId: number) {
    if (confirm('Are you sure you want to cancel this booking?')) {
      this.http.put(`${this.apiUrl}/Reservation/Cancel?ReservationID=${bookingId}`, null)
        .subscribe({
          next: () => {
            this.loadUserBookings();
            this.successMessage = 'Booking cancelled successfully';
          },
          error: (error) => {
            console.error('Error cancelling booking:', error);
            this.errorMessage = 'Failed to cancel booking. Please try again.';
          }
        });
    }
  }


  viewBookingDetails(reservationId: number) {
    const booking = this.bookings.find(b => b.reservationID === reservationId);
    if (booking) {
      this.selectedBooking = booking;

      const authToken = localStorage.getItem('my-auth-token');
      if (authToken) {
        const parsedToken = JSON.parse(authToken);
        const token = parsedToken.token;

        this.http.get<any>(`${this.apiUrl}/Apartment/GetById/${booking.apartmentId}`, {
          headers: { 'my-auth-token': token }
        }).subscribe({
          next: (details) => {
            this.apartmentDetails = {
              ...details,
              country: 'Bosnia and Herzegovina' // Set default country
            };
            this.isModalOpen = true;
          },
          error: (error) => {
            console.error('Error loading apartment details:', error);
            this.errorMessage = 'Failed to load apartment details';
          }
        });
      }
    }
  }

  bookActivity(activityTitle: string) {
    console.log('Booking activity:', activityTitle);
  }

  saveActivity(activityTitle: string) {
    console.log('Saving activity:', activityTitle);
  }

  public handleImageError(): void {
    this.profileImageUrl = this.apiUrl + '/images/default.jpg';
  }

  private async checkBackendAvailability() {
    try {
      const response = await this.http.get(`${this.apiUrl}/health`).toPromise();
      console.log('Backend is available:', response);
      return true;
    } catch (error) {
      console.error('Backend is not available:', error);
      this.errorMessage = 'Backend server is not available. Please try again later.';
      return false;
    }
  }

  private loadUserBookings() {
    const authToken = localStorage.getItem('my-auth-token');
    if (authToken) {
      try {
        const parsedToken = JSON.parse(authToken);
        const userId = parsedToken.myAuthInfo.userId;
        const token = parsedToken.token;

        this.http.get<Reservation[]>(`${this.apiUrl}/Reservation/Get`, {
          headers: { 'my-auth-token': token }
        }).subscribe({
          next: (reservations) => {
            const today = new Date();
            const upcomingReservations = reservations.filter(res =>
              res.accountID === userId &&
              new Date(res.startDate) >= today &&
              res.status
            );

            const bookings: any[] = [];

            upcomingReservations.forEach(reservation => {
              this.http.get<Apartment>(`${this.apiUrl}/Apartment/GetById/${reservation.apartmentId}`, {
                headers: { 'my-auth-token': token }
              }).subscribe({
                next: (apartment) => {
                  bookings.push({
                    ...reservation,
                    apartment: apartment
                  });

                  this.bookings = bookings.sort((a, b) =>
                    new Date(a.startDate).getTime() - new Date(b.startDate).getTime()
                  );
                },
                error: (error) => {
                  console.error('Error loading apartment for booking:', error);
                  this.errorMessage = 'Failed to load apartment details';
                }
              });
            });

            if (upcomingReservations.length === 0) {
              this.bookings = [];
            }
          },
          error: (error) => {
            console.error('Error loading bookings:', error);
            this.errorMessage = 'Failed to load bookings';
          }
        });
      } catch (error) {
        console.error('Error parsing auth token:', error);
        this.errorMessage = 'Invalid authentication token';
      }
    }
  }



  private loadUserTravels() {
    const authToken = localStorage.getItem('my-auth-token');
    if (authToken) {
      try {
        const parsedToken = JSON.parse(authToken);
        const userId = parsedToken.myAuthInfo.userId;
        const token = parsedToken.token;

        this.http.get<Reservation[]>(`${this.apiUrl}/Reservation/Get`, {
          headers: { 'my-auth-token': token }
        }).subscribe({
          next: (reservations) => {
            const today = new Date();
            const pastReservations = reservations.filter(res =>
              res.accountID === userId &&
              new Date(res.endDate) < today &&
              res.status
            );

            const travels: Travel[] = [];

            pastReservations.forEach(reservation => {
              this.http.get<Apartment>(`${this.apiUrl}/Apartment/GetById/${reservation.apartmentId}`, {
                headers: { 'my-auth-token': token }
              }).subscribe({
                next: (apartment) => {
                  const start = new Date(reservation.startDate);
                  const end = new Date(reservation.endDate);
                  const duration = Math.ceil((end.getTime() - start.getTime()) / (1000 * 3600 * 24));

                  travels.push({
                    reservationID: reservation.reservationID,
                    startDate: reservation.startDate,
                    endDate: reservation.endDate,
                    duration: duration,
                    apartment: apartment
                  });

                  this.travels = travels.sort((a, b) =>
                    new Date(b.startDate).getTime() - new Date(a.startDate).getTime()
                  );
                },
                error: (error) => {
                  console.error('Error loading apartment for travel:', error);
                  this.errorMessage = 'Failed to load apartment details';
                }
              });
            });

            if (pastReservations.length === 0) {
              this.travels = [];
            }
          },
          error: (error) => {
            console.error('Error loading travels:', error);
            this.errorMessage = 'Failed to load travels';
          }
        });
      } catch (error) {
        console.error('Error parsing auth token:', error);
        this.errorMessage = 'Invalid authentication token';
      }
    }
  }


  viewTravelDetails(reservationId: number) {
    const travel = this.travels.find(t => t.reservationID === reservationId);
    if (travel) {
      this.selectedBooking = {
        reservationID: travel.reservationID,
        startDate: travel.startDate,
        endDate: travel.endDate,
        apartmentId: travel.apartment.apartmentId
      };
      this.loadApartmentDetails(travel.apartment.apartmentId);
    }
  }

  loadPayments() {
    const authToken = localStorage.getItem('my-auth-token');
    if (authToken) {
      try {
        const parsedToken = JSON.parse(authToken);
        const userId = parsedToken.myAuthInfo.userId;
        const token = parsedToken.token;

        this.http.get<Reservation[]>(`${this.apiUrl}/Reservation/Get`, {
          headers: { 'my-auth-token': token }
        }).subscribe({
          next: (reservations) => {
            const userReservations = reservations.filter(res => res.accountID === userId);
            let totalSpent = 0;
            let upcomingPayments = 0;
            const payments: Payment[] = [];

            userReservations.forEach(reservation => {
              this.http.get<Apartment>(`${this.apiUrl}/Apartment/GetById/${reservation.apartmentId}`, {
                headers: { 'my-auth-token': token }
              }).subscribe({
                next: (apartment) => {
                  const startDate = new Date(reservation.startDate);
                  const endDate = new Date(reservation.endDate);
                  const today = new Date();

                  const nights = Math.ceil((endDate.getTime() - startDate.getTime()) / (1000 * 3600 * 24));

                  const totalAmount = nights * apartment.pricePerNight;

                  const payment: Payment = {
                    reservationID: reservation.reservationID,
                    amount: totalAmount,
                    date: reservation.startDate,
                    status: startDate > today ? 'Upcoming' : 'Completed',
                    apartmentName: apartment.name,
                    pricePerNight: apartment.pricePerNight,
                    nights: nights
                  };

                  if (startDate <= today) {
                    totalSpent += totalAmount;
                  } else {
                    upcomingPayments += totalAmount;
                  }

                  payments.push(payment);

                  this.totalSpent = totalSpent;
                  this.upcomingPayments = upcomingPayments;
                  this.payments = payments.sort((a, b) =>
                    new Date(b.date).getTime() - new Date(a.date).getTime()
                  );
                },
                error: (error) => {
                  console.error('Error loading apartment details:', error);
                  this.errorMessage = 'Failed to load payment details';
                }
              });
            });
          },
          error: (error) => {
            console.error('Error loading payments:', error);
            this.errorMessage = 'Failed to load payments';
          }
        });
      } catch (error) {
        console.error('Error parsing auth token:', error);
        this.errorMessage = 'Invalid authentication token';
      }
    }
  }

  loadUserReviews() {
    const authToken = localStorage.getItem('my-auth-token');
    if (authToken) {
      try {
        const parsedToken = JSON.parse(authToken);
        const userId = parsedToken.myAuthInfo.userId;
        const token = parsedToken.token;

        this.http.get<Review[]>(`${this.apiUrl}/Review/Get`, {
          headers: { 'my-auth-token': token }
        }).subscribe({
          next: (reviews) => {
            const userReviews = reviews.filter(r => r.accountID === userId);
            const reviewsWithApartments: Review[] = [];

            userReviews.forEach(review => {
              const normalizedReview = {
                ...review,
                id: (review as any).id || (review as any).reviewID
              };

              this.http.get<Apartment>(`${this.apiUrl}/Apartment/GetById/${normalizedReview.apartmentId}`, {
                headers: { 'my-auth-token': token }
              }).subscribe({
                next: (apartment) => {
                  reviewsWithApartments.push({
                    ...normalizedReview,
                    apartment: apartment
                  });

                  this.reviews = reviewsWithApartments.sort((a, b) =>
                    new Date(b.dateCreated).getTime() - new Date(a.dateCreated).getTime()
                  );
                },
                error: (error) => {
                  console.error('Error loading apartment for review:', error);
                  this.errorMessage = 'Failed to load apartment details';
                }
              });
            });

            if (userReviews.length === 0) {
              this.reviews = [];
            }
          },
          error: (error) => {
            console.error('Error loading reviews:', error);
            this.errorMessage = 'Failed to load reviews';
          }
        });
      } catch (error) {
        console.error('Error parsing auth token:', error);
        this.errorMessage = 'Invalid authentication token';
      }
    } else {
      this.errorMessage = 'No authentication token found';
    }
  }




  editReview(reviewId: number) {
    console.log('Editing review:', reviewId);
  }

  deleteReview(reviewId: number) {
    if (!reviewId) {
      console.error('Review ID is undefined!');
      this.errorMessage = 'Review ID is missing.';
      return;
    }

    if (confirm('Are you sure you want to delete this review?')) {
      const authToken = localStorage.getItem('my-auth-token');
      if (authToken) {
        const parsedToken = JSON.parse(authToken);
        const token = parsedToken.token;

        this.http.delete(`${this.apiUrl}/Review/Delete/${reviewId}`, {
          headers: { 'my-auth-token': token }
        }).subscribe({
          next: () => {
            this.reviews = this.reviews.filter(r => r.id !== reviewId);
            this.successMessage = 'Review deleted successfully';
          },
          error: (error) => {
            console.error('Error deleting review:', error);
            this.errorMessage = 'Failed to delete review';
          }
        });
      }
    }
  }


  private loadApartmentDetails(apartmentId: number) {
    const authToken = localStorage.getItem('my-auth-token');
    if (authToken) {
      const parsedToken = JSON.parse(authToken);
      const token = parsedToken.token;

      this.http.get<ApartmentDetails>(`${this.apiUrl}/Apartment/GetById/${apartmentId}`, {
        headers: { 'my-auth-token': token }
      }).subscribe({
        next: (details) => {
          this.apartmentDetails = {
            ...details,
            country: 'Bosnia and Herzegovina'
          };
          this.isModalOpen = true;
        },
        error: (error) => {
          console.error('Error loading apartment details:', error);
          this.errorMessage = 'Failed to load apartment details';
        }
      });
    }
  }

  closeModal() {
    this.isModalOpen = false;
    this.selectedBooking = null;
    this.apartmentDetails = null;
  }

  calculateTotalPrice(): number {
    if (this.selectedBooking && this.apartmentDetails) {
      const start = new Date(this.selectedBooking.startDate);
      const end = new Date(this.selectedBooking.endDate);
      const nights = Math.ceil((end.getTime() - start.getTime()) / (1000 * 3600 * 24));
      return nights * this.apartmentDetails.pricePerNight;
    }
    return 0;
  }

  loadCurrentUserId(): void {
    const authToken = localStorage.getItem('my-auth-token');
    if (authToken) {
      try {
        const parsedToken = JSON.parse(authToken);
        this.currentUserId = parsedToken.myAuthInfo.userId;
        if (this.currentUserId) {
          this.loadFilterOptions();
        }
      } catch (error) {
        console.error('Error parsing auth token:', error);
      }
    }
  }

  loadApartments(): void {
    const authToken = localStorage.getItem('my-auth-token');
    if (authToken) {
      try {
        const parsedToken = JSON.parse(authToken);
        const token = parsedToken.token;

        this.http.get<Apartment[]>(`${this.apiUrl}/Apartment/Get`, {
          headers: { 'my-auth-token': token }
        }).subscribe({
          next: (apartments) => {
            this.apartments = apartments;
          },
          error: (error) => {
            console.error('Error loading apartments:', error);
          }
        });
      } catch (error) {
        console.error('Error parsing auth token:', error);
      }
    }
  }

  loadReservations(): void {
    const authToken = localStorage.getItem('my-auth-token');
    if (authToken) {
      try {
        const parsedToken = JSON.parse(authToken);
        const token = parsedToken.token;

        this.http.get<ReservationDTO[]>(`${this.apiUrl}/Reservation/Get`, {
          headers: { 'my-auth-token': token }
        }).subscribe({
          next: (reservations) => {
            console.log('Reservations loaded:', reservations);
            this.reservations = reservations;
            this.filteredReservations = reservations;
            if (this.currentUserId) {
              this.loadFilterOptions();
            }
          },
          error: (error) => {
            console.error('Error loading reservations:', error);
            this.errorMessage = 'Failed to load reservations';
          }
        });
      } catch (error) {
        console.error('Error parsing auth token:', error);
      }
    }
  }

  applyFilter(): void {
    const filterValues = this.filterForm.value;
    this.filteredReservations = this.reservations.filter(reservation => {
      if (filterValues.filterApartmentName &&
          reservation.apartmentName !== filterValues.filterApartmentName) {
        return false;
      }

      if (filterValues.filterCityName &&
          reservation.cityName !== filterValues.filterCityName) {
        return false;
      }

      if (filterValues.filterStatus !== '' && reservation.status !== (filterValues.filterStatus === 'true')) {
        return false;
      }

      if (filterValues.filterCheckInDate) {
        const filterDate = new Date(filterValues.filterCheckInDate);
        filterDate.setHours(0, 0, 0, 0);
        const reservationDate = new Date(reservation.startDate);
        reservationDate.setHours(0, 0, 0, 0);
        if (reservationDate < filterDate) {
          return false;
        }
      }

      if (filterValues.filterCheckOutDate) {
        const filterDate = new Date(filterValues.filterCheckOutDate);
        filterDate.setHours(23, 59, 59, 999);
        const reservationDate = new Date(reservation.endDate);
        reservationDate.setHours(23, 59, 59, 999);
        if (reservationDate > filterDate) {
          return false;
        }
      }

      return true;
    });
  }

  resetFilter(): void {
    this.filterForm.reset();
    this.filteredReservations = this.reservations;
  }

  openReservationModal(reservation?: ReservationDTO): void {
    this.isReservationModalOpen = true;
    if (reservation) {
      this.isEditMode = true;
      this.editingReservationId = reservation.reservationID;
      this.editingApartmentName = reservation.apartmentName || '';

      const formatDateForInput = (dateString: string): string => {
        if (!dateString) return '';
        const date = new Date(dateString);
        if (isNaN(date.getTime())) return '';
        return date.toISOString().split('T')[0];
      };

      this.reservationForm.patchValue({
        apartmentId: reservation.apartmentId,
        startDate: formatDateForInput(reservation.startDate),
        endDate: formatDateForInput(reservation.endDate)
      });
    } else {
      this.isEditMode = false;
      this.editingReservationId = null;
      this.editingApartmentName = '';
      this.reservationForm.reset({
        apartmentId: '',
        startDate: '',
        endDate: ''
      });
    }
  }

  closeReservationModal(): void {
    this.isReservationModalOpen = false;
    this.isEditMode = false;
    this.editingReservationId = null;
    this.editingApartmentName = '';
    this.showCancelConfirmDialog = false;
    this.reservationForm.reset();
  }

  saveReservation(): void {
    if (this.reservationForm.invalid) {
      Object.keys(this.reservationForm.controls).forEach(key => {
        this.reservationForm.get(key)?.markAsTouched();
      });
      return;
    }

    const authToken = localStorage.getItem('my-auth-token');
    if (!authToken) {
      this.errorMessage = 'Authentication token not found';
      return;
    }

    try {
      const parsedToken = JSON.parse(authToken);
      const token = parsedToken.token;
      const formValue = this.reservationForm.value;

      const reservationData = {
        accountID: this.currentUserId || 0,
        apartmentId: formValue.apartmentId,
        startDate: new Date(formValue.startDate).toISOString(),
        endDate: new Date(formValue.endDate).toISOString(),
        status: true
      };

      if (this.isEditMode && this.editingReservationId) {
        const updateData = {
          reservationID: this.editingReservationId,
          accountID: this.currentUserId || 0,
          apartmentId: formValue.apartmentId,
          startDate: new Date(formValue.startDate).toISOString(),
          endDate: new Date(formValue.endDate).toISOString(),
          status: true
        };

        this.http.put(`${this.apiUrl}/Reservation/Update`, updateData, {
          headers: { 'my-auth-token': token }
        }).subscribe({
          next: () => {
            this.successMessage = 'Reservation updated successfully';
            this.closeReservationModal();
            this.loadReservations();
            this.loadFilterOptions();
          },
          error: (error) => {
            console.error('Error updating reservation:', error);
            if (error.error && error.error.errors) {
              const errorMessages = Object.values(error.error.errors).flat();
              this.errorMessage = errorMessages.join(', ');
            } else {
              this.errorMessage = error.error?.message || 'Failed to update reservation';
            }
          }
        });
      } else {
        const reservationData = {
          accountID: this.currentUserId || 0,
          apartmentId: formValue.apartmentId,
          startDate: new Date(formValue.startDate).toISOString(),
          endDate: new Date(formValue.endDate).toISOString(),
          status: true
        };
        this.http.post(`${this.apiUrl}/Reservation/Insert`, reservationData, {
          headers: { 'my-auth-token': token }
        }).subscribe({
          next: () => {
            this.successMessage = 'Reservation created successfully';
            this.closeReservationModal();
            this.loadReservations();
            this.loadFilterOptions();
          },
          error: (error) => {
            console.error('Error creating reservation:', error);
            if (error.error && error.error.errors) {
              const errorMessages = Object.values(error.error.errors).flat();
              this.errorMessage = errorMessages.join(', ');
            } else {
              this.errorMessage = error.error?.message || 'Failed to create reservation';
            }
          }
        });
      }
    } catch (error) {
      console.error('Error parsing auth token:', error);
      this.errorMessage = 'Invalid authentication token';
    }
  }

  deleteReservation(reservationId: number): void {
    if (!confirm('Are you sure you want to delete this reservation?')) {
      return;
    }

    const authToken = localStorage.getItem('my-auth-token');
    if (!authToken) {
      this.errorMessage = 'Authentication token not found';
      return;
    }

    try {
      const parsedToken = JSON.parse(authToken);
      const token = parsedToken.token;

      this.http.delete(`${this.apiUrl}/Reservation/Delete/${reservationId}`, {
        headers: { 'my-auth-token': token }
      }).subscribe({
        next: () => {
          this.successMessage = 'Reservation deleted successfully';
          this.loadReservations();
          this.loadFilterOptions();
        },
        error: (error) => {
          console.error('Error deleting reservation:', error);
          this.errorMessage = 'Failed to delete reservation';
        }
      });
    } catch (error) {
      console.error('Error parsing auth token:', error);
      this.errorMessage = 'Invalid authentication token';
    }
  }

  loadFilterOptions(): void {
    if (!this.currentUserId) {
      return;
    }

    const authToken = localStorage.getItem('my-auth-token');
    if (!authToken) {
      return;
    }

    try {
      const parsedToken = JSON.parse(authToken);
      const token = parsedToken.token;

      this.http.get<{ apartmentNames: string[], cityNames: string[] }>(
        `${this.apiUrl}/Reservation/GetFilterOptions/${this.currentUserId}`,
        { headers: { 'my-auth-token': token } }
      ).subscribe({
        next: (data) => {
          console.log('Filter options loaded:', data);
          this.filterApartmentNames = data.apartmentNames || [];
          this.filterCityNames = data.cityNames || [];
          console.log('Apartment names:', this.filterApartmentNames);
          console.log('City names:', this.filterCityNames);
        },
        error: (error) => {
          console.error('Error loading filter options:', error);
          this.errorMessage = 'Failed to load filter options';
        }
      });
    } catch (error) {
      console.error('Error parsing auth token:', error);
    }
  }

  openCancelConfirmDialog(): void {
    this.showCancelConfirmDialog = true;
  }

  closeCancelConfirmDialog(): void {
    this.showCancelConfirmDialog = false;
  }

  confirmCancelReservation(): void {
    if (!this.editingReservationId) {
      return;
    }

    const authToken = localStorage.getItem('my-auth-token');
    if (!authToken) {
      this.errorMessage = 'Authentication token not found';
      return;
    }

    try {
      const parsedToken = JSON.parse(authToken);
      const token = parsedToken.token;

      this.http.put(`${this.apiUrl}/Reservation/Cancel?ReservationID=${this.editingReservationId}`, null, {
        headers: { 'my-auth-token': token }
      }).subscribe({
        next: () => {
          this.successMessage = 'Reservation cancelled successfully';
          this.closeCancelConfirmDialog();
          this.closeReservationModal();
          this.loadReservations();
          this.loadFilterOptions();
        },
        error: (error) => {
          console.error('Error cancelling reservation:', error);
          this.errorMessage = error.error?.message || 'Failed to cancel reservation';
        }
      });
    } catch (error) {
      console.error('Error parsing auth token:', error);
      this.errorMessage = 'Invalid authentication token';
    }
  }
}
