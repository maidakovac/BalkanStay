import { Component, OnInit, OnDestroy, HostListener } from '@angular/core';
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
export class ApartmentDetailsComponent implements OnInit, OnDestroy {
  apartmentId: number = 0;
  apartment: Apartment | null = null;
  guestCount: number = 2;
  loading: boolean = false;
  errorMessage: string | null = null;
  selectedImage: string = '';
  reviews: any[] = [];
  isReviewFormVisible: boolean = false;
  hasStayedInApartment: boolean = false;
  hasAlreadyReviewed: boolean = false;
  zoomLevel: number = 1;
  panX: number = 0;
  panY: number = 0;
  isDragging: boolean = false;
  lastPanPoint: { x: number; y: number } = { x: 0, y: 0 };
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
        appLog("Apartment ID:", this.apartmentId);
        this.getApartmentDetails();
        this.loadReviews();
      } else {
        appError('Invalid apartment ID');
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
    this.loadReviews();
  }

  loadReviews(): void {
    if (this.apartmentId > 0) {
      this.reviewService.getReviewsForApartment(this.apartmentId).subscribe(reviews => {
          this.reviews = reviews;
          
          if (this.isLoggedIn()) {
            this.checkIfUserAlreadyReviewed();
          }
        },
        (error) => {
          appError('Error fetching reviews:', error);
        });
    } else {
      appWarn('Invalid apartment ID, cannot load reviews.');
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

      
      const userReview = this.reviews.find(review => {
        
        if (review.accountID === userId || review.AccountID === userId) {
          return true;
        }
        
        if (review.account) {
          return review.account.accountID === userId || 
                 review.account.AccountID === userId ||
                 (review.account as any).accountId === userId;
        }
        return false;
      });

      this.hasAlreadyReviewed = !!userReview;
    } catch (error) {
      appError('Error parsing auth token:', error);
      this.hasAlreadyReviewed = false;
    }
  }


  selectImage(imagePath: string) {
    this.selectedImage = imagePath;
    this.resetZoom();
  }

  resetZoom(): void {
    this.zoomLevel = 1;
    this.panX = 0;
    this.panY = 0;
  }

  onImageWheel(event: WheelEvent): void {
    event.preventDefault();
    const delta = event.deltaY > 0 ? -0.15 : 0.15;
    const newZoom = Math.min(Math.max(this.zoomLevel + delta, 1), 5); 
    
    if (newZoom !== this.zoomLevel) {
      
      const wrapper = (event.currentTarget as HTMLElement);
      const rect = wrapper.getBoundingClientRect();
      const wrapperCenterX = rect.width / 2;
      const wrapperCenterY = rect.height / 2;
      
     
      const mouseX = event.clientX - rect.left - wrapperCenterX;
      const mouseY = event.clientY - rect.top - wrapperCenterY;
      
      
      const zoomChange = newZoom / this.zoomLevel;
      this.panX = mouseX - (mouseX - this.panX) * zoomChange;
      this.panY = mouseY - (mouseY - this.panY) * zoomChange;
      
      this.zoomLevel = newZoom;
      
      
      this.constrainPan();
    }
  }

  onImageMouseDown(event: MouseEvent): void {
    if (this.zoomLevel > 1 && event.button === 0) { 
      this.isDragging = true;
      const wrapper = (event.currentTarget as HTMLElement).closest('.main-image-wrapper');
      if (wrapper) {
        const rect = wrapper.getBoundingClientRect();
        this.lastPanPoint = { 
          x: event.clientX - rect.left - this.panX, 
          y: event.clientY - rect.top - this.panY 
        };
      }
      event.preventDefault();
    }
  }

  constrainPan(): void {
    if (this.zoomLevel <= 1) {
      this.panX = 0;
      this.panY = 0;
      return;
    }

    
    const baseSize = 500; 
    const scaledSize = baseSize * this.zoomLevel;
    const maxPan = (scaledSize - baseSize) / 2;
    
    
    this.panX = Math.max(-maxPan * 1.1, Math.min(maxPan * 1.1, this.panX));
    this.panY = Math.max(-maxPan * 1.1, Math.min(maxPan * 1.1, this.panY));
  }

  @HostListener('document:mousemove', ['$event'])
  onDocumentMouseMove(event: MouseEvent): void {
    if (this.isDragging && this.zoomLevel > 1) {
      const wrapper = document.querySelector('.main-image-wrapper') as HTMLElement;
      if (wrapper) {
        const rect = wrapper.getBoundingClientRect();
        this.panX = event.clientX - rect.left - this.lastPanPoint.x;
        this.panY = event.clientY - rect.top - this.lastPanPoint.y;
        this.constrainPan();
      }
    }
  }

  @HostListener('document:mouseup', ['$event'])
  onDocumentMouseUp(): void {
    this.isDragging = false;
  }

  getImageTransform(): string {
    return `translate(${this.panX}px, ${this.panY}px) scale(${this.zoomLevel})`;
  }

  getApartmentDetails() {
    this.loading = true;
    this.apartmentService.getApartmentById(this.apartmentId).subscribe(
      (response) => {
        this.apartment = response;
        this.setGuestCount();
        this.loading = false;
        appLog("Apartment data loaded:", this.apartment);


        if (this.apartment?.imagePaths?.length > 0) {
          this.selectedImage = this.apartment.imagePaths[0];
          appLog("Main image selected:", this.selectedImage);
        } else {
          appWarn("No images found for this apartment");
        }

        
        if (this.isLoggedIn()) {
          this.checkIfUserHasStayed();
        }
      },
      (error) => {
        appError('Error fetching apartment details', error);
        this.errorMessage = 'Sorry, the apartment details could not be loaded.';
        this.loading = false;
      }
    );
  }

  private setGuestCount(): void {
    if (!this.apartment?.cityName) {
      this.guestCount = 2;
      return;
    }

    this.apartmentService.getApartments().subscribe({
      next: (apartments) => {
        const cityApartments = apartments
          .filter(apartment => apartment.cityName === this.apartment?.cityName)
          .sort((a, b) => a.apartmentId - b.apartmentId);

        const apartmentIndex = cityApartments.findIndex(
          apartment => apartment.apartmentId === this.apartmentId
        );

        const guestOptions = [2, 4, 6];
        const safeIndex = apartmentIndex >= 0 ? apartmentIndex : 0;
        this.guestCount = guestOptions[safeIndex % guestOptions.length];
      },
      error: (error) => {
        appError('Error fetching apartments for guest count:', error);
        this.guestCount = 2;
      }
    });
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

          
          const hasStayed = reservations.some(res =>
            res.apartmentId === this.apartmentId &&
            res.status === true &&
            new Date(res.endDate) < today
          );

          this.hasStayedInApartment = hasStayed;
        },
        error: (error) => {
          appError('Error checking user reservations:', error);
          this.hasStayedInApartment = false;
        }
      });
    } catch (error) {
      appError('Error parsing auth token:', error);
      this.hasStayedInApartment = false;
    }
  }

  ngOnDestroy(): void {
    
  }
}
