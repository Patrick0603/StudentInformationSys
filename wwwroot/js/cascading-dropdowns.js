$(document).ready(function() {
    var currentCourseId = $('#courseSelect').val();
    var currentSubjectId = $('#subjectSelect').val();

    $('#departmentSelect').change(function() {
        var departmentId = $(this).val();
        if (departmentId) {
            $.get('/QuestionBank/GetCourses', { departmentId: departmentId }, function(data) {
                var courseSelect = $('#courseSelect');
                courseSelect.empty().append('<option value="">Select Course</option>');
                $.each(data, function(i, item) {
                    courseSelect.append($('<option>').val(item.id).text(item.name));
                });
                courseSelect.prop('disabled', false);
                if (currentCourseId) courseSelect.val(currentCourseId);
            });
        } else {
            $('#courseSelect').empty().append('<option value="">Select Course</option>').prop('disabled', true);
            $('#subjectSelect').empty().append('<option value="">Select Subject</option>').prop('disabled', true);
        }
    });

    $('#courseSelect').change(function() {
        var courseId = $(this).val();
        if (courseId) {
            $.get('/QuestionBank/GetSubjects', { courseId: courseId }, function(data) {
                var subjectSelect = $('#subjectSelect');
                subjectSelect.empty().append('<option value="">Select Subject</option>');
                $.each(data, function(i, item) {
                    subjectSelect.append($('<option>').val(item.id).text(item.name));
                });
                subjectSelect.prop('disabled', false);
                if (currentSubjectId) subjectSelect.val(currentSubjectId);
            });
        } else {
            $('#subjectSelect').empty().append('<option value="">Select Subject</option>').prop('disabled', true);
        }
    });
});
