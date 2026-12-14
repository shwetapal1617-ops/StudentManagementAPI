using System.Data;
using Microsoft.Data.SqlClient;
using StudentManagementAPI.Models;

namespace StudentManagementAPI.Repository
{
    public class StudentRepository
    {
        private readonly string _connectionString;

        public StudentRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");
        }

        // GET ALL STUDENTS
        public List<Student> GetAllStudents()
        {
            List<Student> students = new List<Student>();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string query = "SELECT Id, Name, Email, Course FROM Students";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    con.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            students.Add(new Student
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                Email = reader.GetString(2),
                                Course = reader.GetString(3)
                            });
                        }
                    }
                }
            }

            return students;
        }

        // GET STUDENT BY ID
        public Student? GetStudentById(int id)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string query = "SELECT Id, Name, Email, Course FROM Students WHERE Id = @Id";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

                    con.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Student
                            {
                                Id = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                Email = reader.GetString(2),
                                Course = reader.GetString(3)
                            };
                        }
                    }
                }
            }

            return null;
        }

        // INSERT STUDENT
        public void AddStudent(Student student)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string query = @"INSERT INTO Students (Name, Email, Course)
                                 VALUES (@Name, @Email, @Course)";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = student.Name;
                    cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = student.Email;
                    cmd.Parameters.Add("@Course", SqlDbType.NVarChar, 100).Value = student.Course;

                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // UPDATE STUDENT
        public bool UpdateStudent(Student student)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string query = @"UPDATE Students
                                 SET Name = @Name, Email = @Email, Course = @Course
                                 WHERE Id = @Id";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = student.Id;
                    cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = student.Name;
                    cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = student.Email;
                    cmd.Parameters.Add("@Course", SqlDbType.NVarChar, 100).Value = student.Course;

                    con.Open();
                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        // DELETE STUDENT
        public bool DeleteStudent(int id)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string query = "DELETE FROM Students WHERE Id = @Id";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

                    con.Open();
                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        // DISCONNECTED DATA ACCESS USING DataSet
        public DataSet GetStudentsDataSet()
        {
            DataSet dataSet = new DataSet();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                string query = "SELECT Id, Name, Email, Course FROM Students";

                using (SqlDataAdapter adapter = new SqlDataAdapter(query, con))
                {
                    adapter.Fill(dataSet, "Students");
                }
            }

            return dataSet;
        }

        // TRANSACTION: INSERT STUDENT AND AUDIT RECORD
        // Requires a StudentAudit table in SQL Server.
        public void AddStudentWithAudit(Student student)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                using (SqlTransaction transaction = con.BeginTransaction())
                {
                    try
                    {
                        int studentId;

                        string studentQuery = @"
                            INSERT INTO Students (Name, Email, Course)
                            OUTPUT INSERTED.Id
                            VALUES (@Name, @Email, @Course)";

                        using (SqlCommand cmd = new SqlCommand(
                            studentQuery, con, transaction))
                        {
                            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = student.Name;
                            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = student.Email;
                            cmd.Parameters.Add("@Course", SqlDbType.NVarChar, 100).Value = student.Course;

                            studentId = (int)cmd.ExecuteScalar()!;
                        }

                        string auditQuery = @"
                            INSERT INTO StudentAudit (StudentId, Action, CreatedAt)
                            VALUES (@StudentId, @Action, @CreatedAt)";

                        using (SqlCommand cmd = new SqlCommand(
                            auditQuery, con, transaction))
                        {
                            cmd.Parameters.Add("@StudentId", SqlDbType.Int).Value = studentId;
                            cmd.Parameters.Add("@Action", SqlDbType.NVarChar, 50).Value = "Student Added";
                            cmd.Parameters.Add("@CreatedAt", SqlDbType.DateTime).Value = DateTime.Now;

                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
