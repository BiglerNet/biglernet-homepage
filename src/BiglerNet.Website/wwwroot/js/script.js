// BiglerNet - Interactive Functionality

// Navigation Toggle for Mobile
document.addEventListener('DOMContentLoaded', function() {
    const navToggle = document.querySelector('.nav-toggle');
    const navMenu = document.querySelector('.nav-menu');
    const navLinks = document.querySelectorAll('.nav-link');

    // Toggle mobile menu
    if (navToggle) {
        navToggle.addEventListener('click', function() {
            this.classList.toggle('active');
            navMenu.classList.toggle('active');
        });
    }

    // Close mobile menu when clicking a nav link
    navLinks.forEach(function(link) {
        link.addEventListener('click', function() {
            navToggle.classList.remove('active');
            navMenu.classList.remove('active');
        });
    });

    // Smooth scroll for anchor links
    document.querySelectorAll('a[href^="#"]').forEach(function(anchor) {
        anchor.addEventListener('click', function(e) {
            e.preventDefault();
            const targetId = this.getAttribute('href');
            const targetElement = document.querySelector(targetId);
            
            if (targetElement) {
                const navbarHeight = document.querySelector('.navbar').offsetHeight;
                const targetPosition = targetElement.offsetTop - navbarHeight - 20;
                
                window.scrollTo({
                    top: targetPosition,
                    behavior: 'smooth'
                });
            }
        });
    });

    // Contact Form Handling
    const contactForm = document.getElementById('contactForm');
    if (contactForm) {
        contactForm.addEventListener('submit', async function(e) {
            e.preventDefault();

            const button = this.querySelector('button[type="submit"]');
            const status = this.querySelector('.form-status');
            const showStatus = function(text, isError) {
                status.textContent = text;
                status.classList.toggle('error', isError);
            };

            button.disabled = true;
            showStatus('Sending…', false);

            try {
                const response = await fetch('/api/contact', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(Object.fromEntries(new FormData(this)))
                });

                if (response.ok) {
                    this.reset();
                    showStatus("Thank you! Your message has been sent. We'll be in touch shortly.", false);
                    window._paq?.push(['trackEvent', 'Contact', 'Message sent']);
                } else if (response.status === 429) {
                    showStatus('Too many messages just now. Please try again later, or email contact@biglernet.com.', true);
                } else {
                    throw new Error(`HTTP ${response.status}`);
                }
            } catch {
                showStatus('Sorry, your message could not be sent. Please email contact@biglernet.com instead.', true);
            } finally {
                button.disabled = false;
            }
        });
    }

    // Scroll reveal animation
    const revealElements = document.querySelectorAll('.service-card, .feature-item, .contact-item');
    
    const revealOnScroll = function() {
        const windowHeight = window.innerHeight;
        const elementVisible = 100;
        
        revealElements.forEach(function(element) {
            const elementTop = element.getBoundingClientRect().top;
            if (elementTop < windowHeight - elementVisible) {
                element.style.opacity = '1';
                element.style.transform = 'translateY(0)';
            }
        });
    };
    
    // Initial check
    revealOnScroll();
    
    // Check on scroll
    window.addEventListener('scroll', revealOnScroll);
    
    // Navbar scroll effect
    const navbar = document.querySelector('.navbar');
    
    window.addEventListener('scroll', function() {
        if (window.scrollY > 50) {
            navbar.style.boxShadow = '0 2px 10px rgba(0, 0, 0, 0.15)';
        } else {
            navbar.style.boxShadow = '0 2px 10px rgba(0, 0, 0, 0.1)';
        }
    });
});
