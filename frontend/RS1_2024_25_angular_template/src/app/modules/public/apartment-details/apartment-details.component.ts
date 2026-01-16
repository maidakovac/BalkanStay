import { Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { ApartmentService } from '../../../services/apartment/apartment.service';
import { Apartment } from '../../../models/apartment.model';
import {ReviewService} from '../../../services/review/review.service';
import { MyAuthService } from '../../../services/auth-services/my-auth.service';
import { HttpClient } from '@angular/common/http';
import { Reservation } from '../../../models/reservation.model';


@Component({
  selector: 'app-apartment-details',
  templateUrl: './apartment-details.component.html',
  standalone: false,
  styleUrls: ['./apartment-details.component.css']
})
export class ApartmentDetailsComponent implements OnInit {
  apartmentId: number = 0;
  apartment: Apartment | null = null;
  loading: boolean = false;
  errorMessage: string | null = null;
  selectedImage: string = '';
  reviews: any[] = [];
  isReviewFormVisible: boolean = false;
  hasStayedInApartment: boolean = false;
  hasAlreadyReviewed: boolean = false;
  private apiUrl = 'http://localhost:8000/Reservation';



  constructor(
    private route: ActivatedRoute,
    private apartmentService: ApartmentService,
    private reviewService: ReviewService,
    private authService: MyAuthService,
    private http: HttpClient
  ) { }

  ngOnInit(): void {

    this.route.paramMap.subscribe(params => {
      const id = params.get('id');
      if (id && !isNaN(+id)) {
        this.apartmentId = +id;
        console.log("Apartment ID:", this.apartmentId);
        this.getApartmentDetails();
        this.loadReviews();
      } else {
        console.error('Invalid apartment ID');
        this.errorMessage = 'Invalid apartment ID';
      }
    });


    this.loadReviews();
    this.apartmentId = Number(this.route.snapshot.paramMap.get('id'));
    console.log("Apartment ID:", this.apartmentId);

    this.route.paramMap.subscribe(params => {
      const id = params.get('id');
      if (id && !isNaN(+id)) {
        this.apartmentId = +id;
        this.getApartmentDetails();
      } else {
        console.error('Invalid apartment ID');
        this.errorMessage = 'Invalid apartment ID';
      }
    });
  }
  isLoggedIn(): boolean {
    const loggedInUser = this.authService.getMyAuthInfo();
    return loggedInUser != null;
  }
  openReviewForm(): void {
    this.isReviewFormVisible = true;
  }

  closeReviewForm(): void {
    this.isReviewFormVisible = false;
  }

  onReviewAdded(): void {
    // Reload reviews after a new review is added
    this.loadReviews();
  }

  loadReviews(): void {
    if (this.apartmentId > 0) {
      this.reviewService.getReviewsForApartment(this.apartmentId).subscribe(reviews => {
          this.reviews = reviews;
          // Check if current user has already reviewed this apartment
          if (this.isLoggedIn()) {
            this.checkIfUserAlreadyReviewed();
          }
        },
        (error) => {
          console.error('Error fetching reviews:', error);
        });
    } else {
      console.warn('Invalid apartment ID, cannot load reviews.');
    }
  }

  checkIfUserAlreadyReviewed(): void {
    const authToken = localStorage.getItem('my-auth-token');
    if (!authToken) {
      this.hasAlreadyReviewed = false;
      return;
    }

    try {
      const parsedToken = JSON.parse(authToken);
      const userId = parsedToken.myAuthInfo?.userId;

      if (!userId) {
        this.hasAlreadyReviewed = false;
        return;
      }

      // Check if user has already reviewed this apartment
      // Try different possible property names (camelCase and PascalCase)
      const userReview = this.reviews.find(review => {
        // Check direct accountID property (camelCase or PascalCase)
        if (review.accountID === userId || review.AccountID === userId) {
          return true;
        }
        // Check nested account object
        if (review.account) {
          return review.account.accountID === userId || 
                 review.account.AccountID === userId ||
                 (review.account as any).accountId === userId;
        }
        return false;
      });

      this.hasAlreadyReviewed = !!userReview;
    } catch (error) {
      console.error('Error parsing auth token:', error);
      this.hasAlreadyReviewed = false;
    }
  }


  selectImage(imagePath: string) {
    this.selectedImage = imagePath;
  }

  getApartmentDetails() {
    this.loading = true;
    this.apartmentService.getApartmentById(this.apartmentId).subscribe(
      (response) => {
        this.apartment = response;
        this.loading = false;
        console.log("Apartment data loaded:", this.apartment);


        if (this.apartment?.imagePaths?.length > 0) {
          this.selectedImage = this.apartment.imagePaths[0];
          console.log("Main image selected:", this.selectedImage);
        } else {
          console.warn("No images found for this apartment");
        }

        // Check if user has stayed in this apartment
        if (this.isLoggedIn()) {
          this.checkIfUserHasStayed();
        }
      },
      (error) => {
        console.error('Error fetching apartment details', error);
        this.errorMessage = 'Sorry, the apartment details could not be loaded.';
        this.loading = false;
      }
    );
  }

  checkIfUserHasStayed(): void {
    const authToken = localStorage.getItem('my-auth-token');
    if (!authToken) {
      this.hasStayedInApartment = false;
      return;
    }

    try {
      const parsedToken = JSON.parse(authToken);
      const userId = parsedToken.myAuthInfo?.userId;
      const token = parsedToken.token;

      if (!userId || !token) {
        this.hasStayedInApartment = false;
        return;
      }

      this.http.get<Reservation[]>(`${this.apiUrl}/Get`, {
        headers: { 'my-auth-token': token }
      }).subscribe({
        next: (reservations) => {
          const today = new Date();
          today.setHours(0, 0, 0, 0);

          // Check if user has a completed reservation (endDate < today and status = true) for this apartment
          const hasStayed = reservations.some(res =>
            res.accountID === userId &&
            res.apartmentId === this.apartmentId &&
            res.status === true &&
            new Date(res.endDate) < today
          );

          this.hasStayedInApartment = hasStayed;
        },
        error: (error) => {
          console.error('Error checking user reservations:', error);
          this.hasStayedInApartment = false;
        }
      });
    } catch (error) {
      console.error('Error parsing auth token:', error);
      this.hasStayedInApartment = false;
    }
  }
}
