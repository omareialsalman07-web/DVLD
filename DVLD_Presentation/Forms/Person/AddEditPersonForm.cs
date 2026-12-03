using DVLD_Business;
using DVLD_Presentation.Properties;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DVLD_Presentation.Forms
{
    public partial class AddEditPersonForm : Form
    {
        public delegate void OnCreatePersonFinish(int personID);
        public enum enMode { eAddNew, eEdit }
        
        public OnCreatePersonFinish on_Create_Update_PersonFinish;
        enMode _Mode;
        string _PersonImagePath = null; // the actual path that will be saved to the database
        Person PersonToEdit = null;
        public AddEditPersonForm(enMode mode, Person personToEdit = null)
        {
            InitializeComponent();
            _Mode = mode;

            if (_Mode == enMode.eEdit)
                PersonToEdit = personToEdit;
        }

        private void loadCountries()
        {
            try
            {
                DataTable dtCountries = CountryService.GetAllCountries_ToTable();

                cbCountries.DataSource = dtCountries;
                cbCountries.DisplayMember = "CountryName"; // The column name you want to show in the dropdown
                cbCountries.ValueMember = "CountryID";   // The underlying column name for the ID
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void _SetupConmponents()
        {
            dateTimePicker.MaxDate = DateTime.Today.AddYears(-18);
            rbMale.Select();
            px_PersonImage.Image = Resources.Male;
            lbTitle.Text = (_Mode == enMode.eAddNew) ? "Add New Person" : "Update Person Info";
            loadCountries();
            // FindByUserID the index of the item that matches "Jordan"
            int index = cbCountries.FindStringExact("Jordan");

            // If found, set it as the selected index
            if (index != -1)
            {
                cbCountries.SelectedIndex = index;
            }
        }
        void loadPersonData()
        {
            if (PersonToEdit == null)
            {
                MessageBox.Show("This form was opent with no selected person", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            lbID.Text = PersonToEdit.ID.ToString();
            txtNationalNo.Text = PersonToEdit.NationalNo;
            txtFirstName.Text = PersonToEdit.FirstName;
            txtSeconedName.Text = PersonToEdit.SecondName;
            txtThirdName.Text = PersonToEdit.ThirdName;
            txtLastName.Text = PersonToEdit.LastName;
            txtEmail.Text = PersonToEdit.Email;
            txtAddress.Text = PersonToEdit.Address;
            dateTimePicker.Value = PersonToEdit.DateOfBirth;
            txtPhone.Text = PersonToEdit.Phone;

            if (PersonToEdit.Gendor == Person.enGendor.Male)
                rbMale.Select();
            else
                rbFemale.Select();

            _Load_PersonImage(PersonToEdit.ImagePath, false);
        }

        private void AddEditPersonForm_Load(object sender, EventArgs e)
        {
            _SetupConmponents();

            if (_Mode == enMode.eEdit)
            {
                loadPersonData();
            }

            lkl_RemoveImage.Visible = (px_PersonImage.Image != null) && !string.IsNullOrWhiteSpace(PersonToEdit?.ImagePath);
        }

        private void rbMale_CheckedChanged(object sender, EventArgs e)
        {
            if (px_PersonImage.Tag != null)
                return;

            px_PersonImage.Image = Resources.Male;
        }

        private void rbFemale_CheckedChanged(object sender, EventArgs e)
        {
            if (px_PersonImage.Tag != null)
                return;

            px_PersonImage.Image = Resources.Female;
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void _Load_PersonImage(string imagePath, bool isFinalPath = true)
        {
            // final path means the path will be saved on database becasue the
            // image will be coppied to another file from the selected disk

            if (!String.IsNullOrEmpty(imagePath))
            {
                px_PersonImage.Image?.Dispose();
                // Load into a temporary image, create a cloned Bitmap, and close the file stream immediately
                using (var tempImg = Image.FromFile(imagePath))
                {
                    px_PersonImage.Image = new Bitmap(tempImg);
                }
                px_PersonImage.Tag = imagePath;

                if(isFinalPath)
                    _PersonImagePath = imagePath;
            }
        }

        private void _SavePersonImageInFile()
        {
            try
            {
                string imageName = Guid.NewGuid().ToString() + ".png";
                string newPath = Path.Combine(DVLD_Settings.GetPeoplePicturePath(), imageName);
                File.Copy(px_PersonImage.Tag.ToString(), newPath, true);

                if (_Mode == enMode.eEdit)
                {
                    if (!string.IsNullOrEmpty(PersonToEdit.ImagePath)) // in case we are updating person data (in edit mode)
                    {
                        File.Delete(PersonToEdit.ImagePath);
                    }
                }

                _PersonImagePath = newPath;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void _UpdatePersonImagePath()
        {
            if (px_PersonImage.Tag == null && _Mode == enMode.eEdit)
            {
                if (!string.IsNullOrEmpty(PersonToEdit.ImagePath) &&
                    File.Exists(PersonToEdit.ImagePath))
                {
                    File.Delete(PersonToEdit.ImagePath);

                    _PersonImagePath = null;
                }

                return;
            }

            _SavePersonImageInFile();
        }

        private void _AddNew()
        {

            Person person = new Person(txtNationalNo.Text, txtFirstName.Text, txtSeconedName.Text,
                txtThirdName.Text, txtLastName.Text, dateTimePicker.Value,
                (rbMale.Checked) ? Person.enGendor.Male : Person.enGendor.Female, txtAddress.Text, txtPhone.Text,
                 txtEmail.Text, Convert.ToInt32(cbCountries.SelectedValue), _PersonImagePath);

            try
            {
                int personID;
                if ((personID = PersonService.AddNewPerson(person)) != -1)
                {
                    MessageBox.Show("Added new person successfully!", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    on_Create_Update_PersonFinish?.Invoke(personID);
                    Close();
                }
                else
                {
                    var result = MessageBox.Show("Can't add new person!", "Error", MessageBoxButtons.RetryCancel, MessageBoxIcon.Error);
                    if (result == DialogResult.Retry)
                    {
                        _AddNew();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }
        
        private void _FillPersonObject()
        {
            PersonToEdit.NationalNo = txtNationalNo.Text;
            PersonToEdit.FirstName = txtFirstName.Text;
            PersonToEdit.SecondName = txtSeconedName.Text;
            PersonToEdit.ThirdName = txtThirdName.Text;
            PersonToEdit.LastName = txtLastName.Text;


            if (rbMale.Checked)
                PersonToEdit.Gendor = Person.enGendor.Male;
            else
                PersonToEdit.Gendor = Person.enGendor.Female;

            PersonToEdit.Email = txtEmail.Text;
            PersonToEdit.Address = txtAddress.Text;
            PersonToEdit.DateOfBirth = dateTimePicker.Value;
            PersonToEdit.Phone = txtPhone.Text;
            PersonToEdit.NationalityCountryID = Convert.ToInt32(cbCountries.SelectedValue);
            PersonToEdit.ImagePath = _PersonImagePath;
        }

        private void _Update()
        {
            _FillPersonObject();

            try
            {
                if (PersonService.UpdatePerson(PersonToEdit))
                {
                    MessageBox.Show("Updated person info successfully!", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    on_Create_Update_PersonFinish?.Invoke(PersonToEdit.ID);
                    Close();
                }
                else
                {
                    var result = MessageBox.Show("Can't update person info!", "Error", MessageBoxButtons.RetryCancel, MessageBoxIcon.Error);
                    if (result == DialogResult.Retry)
                    {
                        _Update();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (String.IsNullOrEmpty(txtNationalNo.Text) || String.IsNullOrEmpty(txtFirstName.Text)
                || String.IsNullOrEmpty(txtSeconedName.Text) || String.IsNullOrEmpty(txtLastName.Text)
                || String.IsNullOrEmpty(txtAddress.Text) || String.IsNullOrEmpty(txtPhone.Text))
            {
                MessageBox.Show("Please fill all the fields!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _UpdatePersonImagePath();
            if (_Mode == enMode.eAddNew)
                _AddNew();
            else
                _Update();
        }

        private void txtEmpty_Validating(object sender, CancelEventArgs e)
        {
            TextBox textBox = (TextBox)sender;
            if (string.IsNullOrWhiteSpace(textBox.Text))
            {
                errorProvider1.SetError(textBox, "This control should have a value!");
            }
            else
            {
                errorProvider1.SetError(textBox, "");
            }
        }

        private void txtNationalNo_Validating(object sender, CancelEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(txtNationalNo.Text))
                {
                    errorProvider1.SetError(txtNationalNo, "This control should have a value!");
                }
                else if (PersonService.isExist(txtNationalNo.Text))
                {
                    errorProvider1.SetError(txtNationalNo, "Another person has the same value!");
                }
                else
                {
                    errorProvider1.SetError(txtNationalNo, "");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void lkl_SetImage_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            openFileDialog1.Filter = @"Image Files|*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.tif;
                                    *.tiff;*.webp;*.ico;*.svg";

            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                string selectedFilePath = openFileDialog1.FileName;

                // Dispose of the old image safely if it exists
                if (pictureBox1.Image != null)
                {
                    pictureBox1.Image.Dispose();
                    pictureBox1.Image = null;
                }

                _Load_PersonImage(selectedFilePath);
                lkl_RemoveImage.Visible = true;
            }
        }

        private void lkl_RemoveImage_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            px_PersonImage.Image?.Dispose();
            px_PersonImage.Image = null;
            px_PersonImage.Tag = null;

            _PersonImagePath = null;

            px_PersonImage.Image = rbMale.Checked
                ? Resources.Male
                : Resources.Female;

            lkl_RemoveImage.Visible = false;
        }
    }
}