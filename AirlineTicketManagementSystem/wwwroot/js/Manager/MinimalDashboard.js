/**
 * Chuyển đổi TAB và tự động gửi form để Backend lọc dữ liệu
 */
function switchTab(tabName) {
    const input = document.getElementById('activeTabInput');
    if (input) {
        input.value = tabName;
        document.getElementById('filterForm').submit();
    }
}

/**
 * Xuất Excel từ bảng hiện tại (Dùng SheetJS)
 */
function exportToExcel() {
    const table = document.getElementById("mainDataTable");
    if (!table) return;

    const ws = XLSX.utils.table_to_sheet(table);
    const wb = XLSX.utils.book_new();
    const tabName = document.getElementById('activeTabInput').value;

    XLSX.utils.book_append_sheet(wb, ws, "BaoCao");
    XLSX.writeFile(wb, `Bao_Cao_${tabName}_${new Date().getTime()}.xlsx`);
}

/**
 * Xuất PDF (Chụp màn hình div reportContent)
 */
async function exportToPDF() {
    const { jsPDF } = window.jspdf;
    const element = document.getElementById('reportContent');
    if (!element) return;

    try {
        const canvas = await html2canvas(element, { scale: 2 });
        const imgData = canvas.toDataURL('image/png');

        const pdf = new jsPDF('p', 'mm', 'a4');
        const imgProps = pdf.getImageProperties(imgData);
        const pdfWidth = pdf.internal.pageSize.getWidth();
        const pdfHeight = (imgProps.height * pdfWidth) / imgProps.width;

        pdf.text("BAO CAO QUAN LY - AIRLINE SYSTEM", 10, 10);
        pdf.addImage(imgData, 'PNG', 0, 20, pdfWidth, pdfHeight);
        pdf.save(`BaoCao_${new Date().getTime()}.pdf`);
    } catch (error) {
        console.error("Lỗi xuất PDF:", error);
    }
}