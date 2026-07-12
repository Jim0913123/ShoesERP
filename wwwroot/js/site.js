// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// UI Enhancements
document.addEventListener('DOMContentLoaded', function() {
    const sidebarToggles = document.querySelectorAll('[data-sidebar-toggle]');
    const sidebarBackdrop = document.querySelector('[data-sidebar-backdrop]');
    const desktopSidebarQuery = window.matchMedia('(min-width: 769px)');
    const sidebarPreference = localStorage.getItem('warehouse-sidebar-collapsed');
    if (sidebarPreference === 'true' && desktopSidebarQuery.matches) {
        document.body.classList.add('sidebar-collapsed');
    }

    const closeMobileSidebar = () => {
        document.body.classList.remove('sidebar-mobile-open');
        sidebarToggles.forEach(toggle => toggle.setAttribute('aria-expanded', 'false'));
    };

    sidebarToggles.forEach(toggle => {
        toggle.addEventListener('click', () => {
            if (desktopSidebarQuery.matches) {
                document.body.classList.toggle('sidebar-collapsed');
                localStorage.setItem('warehouse-sidebar-collapsed', document.body.classList.contains('sidebar-collapsed'));
                return;
            }

            const isOpen = document.body.classList.toggle('sidebar-mobile-open');
            sidebarToggles.forEach(item => item.setAttribute('aria-expanded', String(isOpen)));
        });
    });

    sidebarBackdrop?.addEventListener('click', closeMobileSidebar);
    document.querySelectorAll('.sidebar a, .sidebar button[type="submit"]').forEach(item => {
        item.addEventListener('click', () => {
            if (!desktopSidebarQuery.matches) {
                closeMobileSidebar();
            }
        });
    });

    desktopSidebarQuery.addEventListener?.('change', event => {
        closeMobileSidebar();
        if (event.matches && localStorage.getItem('warehouse-sidebar-collapsed') === 'true') {
            document.body.classList.add('sidebar-collapsed');
        } else if (!event.matches) {
            document.body.classList.remove('sidebar-collapsed');
        }
    });

    document.querySelectorAll('.data-table').forEach(table => {
        const labels = Array.from(table.querySelectorAll('thead th')).map(th => th.textContent.trim());
        table.querySelectorAll('tbody tr').forEach(row => {
            Array.from(row.children).forEach((cell, index) => {
                if (labels[index]) {
                    cell.dataset.label = labels[index];
                }
            });
        });
    });

    const hydrateResponsiveTables = root => {
        root.querySelectorAll('.data-table').forEach(table => {
            const labels = Array.from(table.querySelectorAll('thead th')).map(th => th.textContent.trim());
            table.querySelectorAll('tbody tr').forEach(row => {
                Array.from(row.children).forEach((cell, index) => {
                    if (labels[index]) {
                        cell.dataset.label = labels[index];
                    }
                });
            });
        });
    };

    const bindDateFilters = root => {
        root.querySelectorAll('[data-date-filter-form]').forEach(form => {
            form.addEventListener('submit', async event => {
                event.preventDefault();
                await refreshMainContent(new URLSearchParams(new FormData(form)).toString());
            });
        });

        root.querySelectorAll('[data-date-filter-refresh]').forEach(button => {
            button.addEventListener('click', async () => {
                await refreshMainContent(window.location.search.replace(/^\?/, ''));
            });
        });
    };

    const bindDatePreservingForms = root => {
        root.querySelectorAll('form[method="get"]:not([data-date-filter-form])').forEach(form => {
            form.addEventListener('submit', () => {
                const currentParams = new URLSearchParams(window.location.search);
                ['quickFilter', 'dateFrom', 'dateTo'].forEach(key => {
                    if (!currentParams.has(key) || form.querySelector(`[name="${key}"]`)) {
                        return;
                    }

                    const input = document.createElement('input');
                    input.type = 'hidden';
                    input.name = key;
                    input.value = currentParams.get(key) || '';
                    form.appendChild(input);
                });
            });
        });
    };

    const showAuditExportStatus = (root, message, type) => {
        const status = root.querySelector('[data-export-status], [data-audit-export-status]') ||
            document.querySelector('[data-export-status], [data-audit-export-status]');
        if (!status) {
            return;
        }

        status.textContent = message;
        status.classList.remove('is-success', 'is-error', 'is-info');
        status.classList.add(`is-${type}`);
        status.hidden = false;

        if (type === 'success') {
            setTimeout(() => {
                status.hidden = true;
            }, 4500);
        }
    };

    const getFileNameFromDisposition = disposition => {
        if (!disposition) {
            return null;
        }

        const utfMatch = disposition.match(/filename\*=UTF-8''([^;]+)/i);
        if (utfMatch?.[1]) {
            return decodeURIComponent(utfMatch[1].replace(/"/g, ''));
        }

        const match = disposition.match(/filename="?([^";]+)"?/i);
        return match?.[1] || null;
    };

    const bindAuditExports = root => {
        root.querySelectorAll('[data-audit-export], [data-file-export]').forEach(button => {
            if (button.dataset.auditExportBound === 'true') {
                return;
            }

            button.dataset.auditExportBound = 'true';
            button.addEventListener('click', async event => {
                event.preventDefault();
                const url = button.getAttribute('href');
                if (!url || button.classList.contains('is-loading')) {
                    return;
                }

                const originalText = button.textContent.trim();
                const label = button.querySelector('span');
                button.classList.add('is-loading');
                button.setAttribute('aria-busy', 'true');
                if (label) {
                    label.textContent = button.dataset.loadingText || 'Generating...';
                }
                showAuditExportStatus(root, button.dataset.exportLoadingMessage || 'Generating Excel export...', 'info');

                try {
                    const response = await fetch(url, {
                        headers: { 'X-Requested-With': 'XMLHttpRequest' }
                    });

                    if (response.status === 204) {
                        showAuditExportStatus(root, button.dataset.exportEmptyMessage || 'No records available to export.', 'error');
                        return;
                    }

                    if (!response.ok) {
                        throw new Error('Export failed.');
                    }

                    const blob = await response.blob();
                    const downloadUrl = URL.createObjectURL(blob);
                    const link = document.createElement('a');
                    link.href = downloadUrl;
                    link.download = getFileNameFromDisposition(response.headers.get('Content-Disposition')) || 'audit_logs.xlsx';
                    document.body.appendChild(link);
                    link.click();
                    link.remove();
                    URL.revokeObjectURL(downloadUrl);
                    showAuditExportStatus(root, button.dataset.exportSuccessMessage || 'Audit logs exported successfully.', 'success');
                } catch (error) {
                    showAuditExportStatus(root, button.dataset.exportErrorMessage || 'Export could not be completed. Please try again.', 'error');
                } finally {
                    button.classList.remove('is-loading');
                    button.removeAttribute('aria-busy');
                    if (label) {
                        label.textContent = originalText || 'Export to Excel';
                    }
                }
            });
        });
    };

    const refreshMainContent = async queryString => {
        const mainContent = document.querySelector('.main-content');
        if (!mainContent) {
            return;
        }

        const url = `${window.location.pathname}${queryString ? `?${queryString}` : ''}`;
        mainContent.classList.add('is-refreshing');
        try {
            const response = await fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
            if (!response.ok) {
                throw new Error('Unable to refresh date filter.');
            }

            const html = await response.text();
            const documentFragment = new DOMParser().parseFromString(html, 'text/html');
            const replacement = documentFragment.querySelector('.main-content');
            if (!replacement) {
                window.location.href = url;
                return;
            }

            mainContent.innerHTML = replacement.innerHTML;
            hydrateResponsiveTables(mainContent);
            bindDateFilters(mainContent);
            bindDatePreservingForms(mainContent);
            bindAuditExports(mainContent);
            window.history.pushState({}, '', url);
        } catch (error) {
            window.location.href = url;
        } finally {
            mainContent.classList.remove('is-refreshing');
        }
    };

    bindDateFilters(document);

    bindDatePreservingForms(document);

    bindAuditExports(document);

    window.addEventListener('popstate', async () => {
        const mainContent = document.querySelector('.main-content');
        if (!mainContent) {
            return;
        }

        mainContent.classList.add('is-refreshing');
        try {
            const response = await fetch(window.location.href, { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
            const html = await response.text();
            const documentFragment = new DOMParser().parseFromString(html, 'text/html');
            const replacement = documentFragment.querySelector('.main-content');
            if (replacement) {
                mainContent.innerHTML = replacement.innerHTML;
                hydrateResponsiveTables(mainContent);
                bindDateFilters(mainContent);
                bindDatePreservingForms(mainContent);
                bindAuditExports(mainContent);
            }
        } finally {
            mainContent.classList.remove('is-refreshing');
        }
    });

    const detailsModalElement = document.getElementById('detailsModal');
    const detailsModalBody = document.getElementById('detailsModalBody');
    const detailsModalTitle = document.getElementById('detailsModalTitle');
    const detailsModal = detailsModalElement && window.bootstrap
        ? new bootstrap.Modal(detailsModalElement)
        : null;

    document.querySelectorAll('[data-details-modal]').forEach(link => {
        link.addEventListener('click', async event => {
            if (!detailsModal || !detailsModalBody || !detailsModalTitle) {
                return;
            }

            event.preventDefault();
            const url = link.getAttribute('href');
            if (!url) {
                return;
            }

            detailsModalTitle.textContent = link.dataset.detailsTitle || 'Details';
            detailsModalBody.innerHTML = '<div class="details-modal-loading">Loading details...</div>';
            detailsModal.show();

            try {
                const response = await fetch(url, {
                    headers: { 'X-Requested-With': 'XMLHttpRequest' }
                });

                if (!response.ok) {
                    throw new Error('Unable to load details.');
                }

                const html = await response.text();
                const documentFragment = new DOMParser().parseFromString(html, 'text/html');
                const content = documentFragment.querySelector('.main-content') || documentFragment.body;
                const pageTitle = content.querySelector('.page-title h1, .page-header h1');

                if (pageTitle?.textContent?.trim()) {
                    detailsModalTitle.textContent = pageTitle.textContent.trim();
                }

                detailsModalBody.innerHTML = content.innerHTML;
                detailsModalBody.querySelectorAll('.breadcrumb-link').forEach(backLink => backLink.remove());
                detailsModalBody.querySelectorAll('.data-table').forEach(table => {
                    const labels = Array.from(table.querySelectorAll('thead th')).map(th => th.textContent.trim());
                    table.querySelectorAll('tbody tr').forEach(row => {
                        Array.from(row.children).forEach((cell, index) => {
                            if (labels[index]) {
                                cell.dataset.label = labels[index];
                            }
                        });
                    });
                });
            } catch (error) {
                detailsModalBody.innerHTML = '<div class="alert alert-danger">Details could not be loaded. Please try again.</div>';
            }
        });
    });

    // Add smooth transitions to tables on hover
    const tableRows = document.querySelectorAll('.table tbody tr');
    tableRows.forEach(row => {
        row.style.transition = 'background-color 0.2s ease';
    });

    // Add animations to metric cards
    const metricCards = document.querySelectorAll('.metric-card');
    metricCards.forEach((card, index) => {
        card.style.opacity = '0';
        card.style.transform = 'translateY(20px)';
        card.style.transition = `opacity 0.3s ease ${index * 0.05}s, transform 0.3s ease ${index * 0.05}s`;
        
        setTimeout(() => {
            card.style.opacity = '1';
            card.style.transform = 'translateY(0)';
        }, 50);
    });

    // Form validation styling
    const forms = document.querySelectorAll('form.needs-validation');
    forms.forEach(form => {
        form.addEventListener('submit', function(e) {
            if (!form.checkValidity()) {
                e.preventDefault();
                e.stopPropagation();
            }
            form.classList.add('was-validated');
        });
    });

    // Add tooltips to action buttons
    const actionButtons = document.querySelectorAll('.btn-group .btn');
    actionButtons.forEach(btn => {
        btn.addEventListener('mouseenter', function() {
            this.style.transform = 'scale(1.05)';
        });
        btn.addEventListener('mouseleave', function() {
            this.style.transform = 'scale(1)';
        });
    });

    // Add success message auto-dismiss
    const alerts = document.querySelectorAll('.alert:not(.alert-danger)');
    alerts.forEach(alert => {
        setTimeout(() => {
            alert.style.opacity = '1';
            alert.style.transition = 'opacity 0.3s ease';
        }, 100);
    });

    // Enhance button clicks with visual feedback
    const buttons = document.querySelectorAll('.btn');
    buttons.forEach(btn => {
        btn.addEventListener('click', function(e) {
            const ripple = document.createElement('span');
            ripple.style.position = 'absolute';
            ripple.style.borderRadius = '50%';
            ripple.style.backgroundColor = 'rgba(255, 255, 255, 0.5)';
            ripple.style.transform = 'scale(0)';
            ripple.style.animation = 'ripple 0.6s ease-out';
            ripple.style.pointerEvents = 'none';
            
            this.style.position = 'relative';
            this.style.overflow = 'hidden';
            this.appendChild(ripple);
            
            setTimeout(() => ripple.remove(), 600);
        });
    });
});

// Add ripple animation
const style = document.createElement('style');
style.innerHTML = `
    @keyframes ripple {
        to {
            transform: scale(4);
            opacity: 0;
        }
    }
`;
document.head.appendChild(style);
