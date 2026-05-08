import { Component, OnInit, OnDestroy, HostListener } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { ApartmentService } from '../../../services/apartment/apartment.service';
import { Apartment } from '../../../models/apartment.model';
import {ReviewService} from '../../../services/review/review.service';
import { MyAuthService } from '../../../services/auth-services/my-auth.service';
import { HttpClient } from '@angular/common/http';
import { Reservation } from '../../../models/reservation.model';
import { TranslateService } from '@ngx-translate/core';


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
  private readonly amenitiesTranslations: Record<string, string> = {
    'Besplatan parking': 'Free parking',
    'Klima uređaj': 'Air conditioning',
    'Veš mašina': 'Washing machine',
    'Pogled s terase': 'Terrace view',
    'Bazen': 'Pool',
    'Sauna': 'Sauna'
  };
  private readonly rulesTranslations: Record<string, string> = {
    'Zabranjeno pusenje': 'No smoking',
    'Zabranjene zabave': 'No parties',
    'Dozvoljeni ljubimci': 'Pets allowed',
    'Zabranjeno prekoracenje kapaciteta osoba': 'No exceeding guest capacity',
    'Zabranjeno NESTO': 'Restricted'
  };
  private readonly toiletriesTranslations: Record<string, string> = {
    'Sapun': 'Soap',
    'Šampon': 'Shampoo',
    'Regenerator': 'Conditioner',
    'Fen': 'Hair dryer',
    'Peškiri': 'Towels'
  };
  private readonly descriptionTranslations: Record<string, string> = {
    'A stylish and modern apartment in a prime location, perfect for travelers.': 'Moderan i elegantan apartman na odličnoj lokaciji, idealan za putnike.',
    'Charming apartment near Baščaršija with traditional decor.': 'Šarmantan apartman blizu Baščaršije s tradicionalnim uređenjem.',
    'Modern apartment with a beautiful city view.': 'Moderan apartman sa prelijepim pogledom na grad.',
    'A cozy and charming space with elegant decor.': 'Ugodan i šarmantan prostor sa elegantnim uređenjem.',
    'Stunning apartment with a direct view of the Old Bridge.': 'Prelijep apartman sa direktnim pogledom na Stari most.',
    'Quiet and relaxing stay in the heart of Herzegovina.': 'Miran i opuštajući boravak u srcu Hercegovine.',
    'Bright and spacious apartment with plenty of natural light.': 'Svijetao i prostran apartman sa mnogo prirodnog svjetla.',
    'Apartment next to the famous Pannonian Lakes.': 'Apartman pored poznatih Panonskih jezera.',
    'Well-furnished and comfortable apartment for travelers.': 'Dobro opremljen i udoban apartman za putnike.',
    'A luxury apartment with high-end amenities.': 'Luksuzan apartman sa vrhunskim sadržajima.',
    'Penthouse with a skyline view of Zagreb.': 'Penthouse sa panoramskim pogledom na Zagreb.',
    'Charming old town apartment near historical landmarks.': 'Šarmantan apartman u starom gradu blizu historijskih znamenitosti.',
    'A luxurious apartment right by the Adriatic Sea.': 'Luksuzan apartman tik uz Jadransko more.',
    'Beautiful apartment overlooking the Rijeka harbor.': 'Prelijep apartman s pogledom na riječku luku.',
    'Stay in an elegant historic coastal apartment.': 'Boravite u elegantnom historijskom priobalnom apartmanu.',
    'A cozy retreat with a breathtaking mountain view.': 'Ugodno utočište sa zadivljujućim pogledom na planine.',
    'Apartment next to the famous Pula Arena.': 'Apartman pored poznate Pulske arene.',
    'Enjoy the Adriatic coast in this beachfront apartment.': 'Uživajte na jadranskoj obali u ovom apartmanu uz plažu.',
    'Modern apartment in the city center.': 'Moderan apartman u centru grada.',
    'Relaxing stay by the Sava River.': 'Opuštajući boravak uz rijeku Savu.',
    'A unique apartment in the famous bohemian quarter.': 'Jedinstven apartman u poznatoj boemskoj četvrti.',
    'Modern loft in the heart of the city.': 'Moderan loft u srcu grada.',
    'Stay next to the historical Petrovaradin Fortress.': 'Boravite pored historijske Petrovaradinske tvrđave.',
    'Relax by the beautiful Danube River.': 'Odmorite uz prelijepu rijeku Dunav.',
    'Stay in a beautifully restored historic building.': 'Boravite u prelijepo obnovljenoj historijskoj zgradi.',
    'Perfect location next to the iconic Stone Bridge.': 'Savršena lokacija pored ikoničnog Kamenog mosta.',
    'Spacious and elegant suite in the city center.': 'Prostran i elegantan apartman u centru grada.',
    'Stunning views of Lake Ohrid.': 'Predivan pogled na Ohridsko jezero.',
    "Charming apartment in Ohrid's historic center.": 'Šarmantan apartman u historijskom centru Ohrida.',
    'High-end suite with a private balcony and lake view.': 'Vrhunski apartman sa privatnim balkonom i pogledom na jezero.',
    'Penthouse apartment in the heart of Sofia.': 'Penthouse apartman u srcu Sofije.',
    'Modern loft in downtown Sofia.': 'Moderan loft u centru Sofije.',
    'Premium business-class apartment.': 'Premium apartman poslovne klase.',
    'Beachfront apartment in Varna.': 'Apartman uz plažu u Varni.',
    'Luxury retreat near Varna Beach.': 'Luksuzno utočište u blizini plaže u Varni.',
    'Cozy apartment near Varna Cathedral.': 'Ugodan apartman blizu Varna katedrale.',
    'Luxury stay near the Budva beaches.': 'Luksuzan boravak blizu budvanskih plaža.',
    'Modern apartment overlooking the Adriatic Sea.': 'Moderan apartman s pogledom na Jadransko more.',
    'Enjoy breathtaking bay views from this stunning apartment.': 'Uživajte u zadivljujućem pogledu na zaliv iz ovog prelijepog apartmana.',
    'Modern loft in downtown Tirana.': 'Moderan loft u centru Tirane.',
    'Beautiful beachfront apartment.': 'Prelijep apartman uz plažu.',
    'Luxury apartment with a stunning harbor view.': 'Luksuzan apartman sa zadivljujućim pogledom na luku.',
    'Amazing view of the iconic White Tower.': 'Nevjerovatan pogled na ikonični Bijeli toranj.',
    'Exclusive penthouse with panoramic views.': 'Ekskluzivan penthouse sa panoramskim pogledom.',
    'Modern apartment in the heart of Patras.': 'Moderan apartman u srcu Patrasa.',
    'Luxury stay with direct beach access.': 'Luksuzan boravak sa direktnim pristupom plaži.'
  };



  constructor(
    private route: ActivatedRoute,
    private apartmentService: ApartmentService,
    private reviewService: ReviewService,
    private authService: MyAuthService,
    private http: HttpClient,
    private translate: TranslateService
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

  private isEnglishLanguage(): boolean {
    return this.translate.currentLang === 'en';
  }

  translateAmenity(amenity: string): string {
    if (!this.isEnglishLanguage()) {
      return amenity;
    }
    return this.amenitiesTranslations[amenity] || amenity;
  }

  translateRule(rule: string): string {
    if (!this.isEnglishLanguage()) {
      return rule;
    }
    return this.rulesTranslations[rule] || rule;
  }

  translateToiletry(toiletry: string): string {
    if (!this.isEnglishLanguage()) {
      return toiletry;
    }
    return this.toiletriesTranslations[toiletry] || toiletry;
  }

  translateDescription(description: string): string {
    if (this.isEnglishLanguage()) {
      return description;
    }
    return this.descriptionTranslations[description] || description;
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
