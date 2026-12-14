-- The 28 states and 8 union territories of India, the main cities of each (DDL 059), and the cities companies already
-- use (dbo.Customers, where the state is one of these names). Only missing values are added, so values an admin added,
-- renamed or turned off later are kept. More cities: Admin Panel > Settings > States and cities.
SET NOCOUNT ON;

INSERT dbo.States (Name, SortOrder)
SELECT s.Name, 0
FROM (VALUES
    (N'Andaman and Nicobar Islands'), (N'Andhra Pradesh'), (N'Arunachal Pradesh'), (N'Assam'), (N'Bihar'), (N'Chandigarh'),
    (N'Chhattisgarh'), (N'Dadra and Nagar Haveli and Daman and Diu'), (N'Delhi'), (N'Goa'), (N'Gujarat'), (N'Haryana'),
    (N'Himachal Pradesh'), (N'Jammu and Kashmir'), (N'Jharkhand'), (N'Karnataka'), (N'Kerala'), (N'Ladakh'), (N'Lakshadweep'),
    (N'Madhya Pradesh'), (N'Maharashtra'), (N'Manipur'), (N'Meghalaya'), (N'Mizoram'), (N'Nagaland'), (N'Odisha'),
    (N'Puducherry'), (N'Punjab'), (N'Rajasthan'), (N'Sikkim'), (N'Tamil Nadu'), (N'Telangana'), (N'Tripura'),
    (N'Uttar Pradesh'), (N'Uttarakhand'), (N'West Bengal')
) AS s (Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.States x WHERE x.Name = s.Name);

INSERT dbo.Cities (StateId, Name)
SELECT st.Id, c.City
FROM (VALUES
    (N'Andaman and Nicobar Islands', N'Port Blair'),
    (N'Andhra Pradesh', N'Visakhapatnam'), (N'Andhra Pradesh', N'Vijayawada'), (N'Andhra Pradesh', N'Guntur'), (N'Andhra Pradesh', N'Nellore'),
    (N'Andhra Pradesh', N'Kurnool'), (N'Andhra Pradesh', N'Tirupati'), (N'Andhra Pradesh', N'Kakinada'), (N'Andhra Pradesh', N'Rajahmundry'),
    (N'Andhra Pradesh', N'Kadapa'), (N'Andhra Pradesh', N'Anantapur'), (N'Andhra Pradesh', N'Amaravati'),
    (N'Arunachal Pradesh', N'Itanagar'), (N'Arunachal Pradesh', N'Naharlagun'), (N'Arunachal Pradesh', N'Pasighat'), (N'Arunachal Pradesh', N'Tawang'),
    (N'Assam', N'Guwahati'), (N'Assam', N'Dispur'), (N'Assam', N'Dibrugarh'), (N'Assam', N'Silchar'), (N'Assam', N'Jorhat'),
    (N'Assam', N'Tezpur'), (N'Assam', N'Nagaon'),
    (N'Bihar', N'Patna'), (N'Bihar', N'Gaya'), (N'Bihar', N'Bhagalpur'), (N'Bihar', N'Muzaffarpur'), (N'Bihar', N'Darbhanga'),
    (N'Bihar', N'Purnia'), (N'Bihar', N'Begusarai'), (N'Bihar', N'Arrah'),
    (N'Chandigarh', N'Chandigarh'),
    (N'Chhattisgarh', N'Raipur'), (N'Chhattisgarh', N'Bhilai'), (N'Chhattisgarh', N'Bilaspur'), (N'Chhattisgarh', N'Korba'),
    (N'Chhattisgarh', N'Durg'), (N'Chhattisgarh', N'Rajnandgaon'),
    (N'Dadra and Nagar Haveli and Daman and Diu', N'Silvassa'), (N'Dadra and Nagar Haveli and Daman and Diu', N'Daman'),
    (N'Dadra and Nagar Haveli and Daman and Diu', N'Diu'),
    (N'Delhi', N'New Delhi'), (N'Delhi', N'Delhi'),
    (N'Goa', N'Panaji'), (N'Goa', N'Margao'), (N'Goa', N'Vasco da Gama'), (N'Goa', N'Mapusa'), (N'Goa', N'Ponda'),
    (N'Gujarat', N'Ahmedabad'), (N'Gujarat', N'Surat'), (N'Gujarat', N'Vadodara'), (N'Gujarat', N'Rajkot'), (N'Gujarat', N'Gandhinagar'),
    (N'Gujarat', N'Bhavnagar'), (N'Gujarat', N'Jamnagar'), (N'Gujarat', N'Junagadh'), (N'Gujarat', N'Anand'), (N'Gujarat', N'Vapi'),
    (N'Gujarat', N'Bharuch'), (N'Gujarat', N'Gandhidham'),
    (N'Haryana', N'Gurugram'), (N'Haryana', N'Faridabad'), (N'Haryana', N'Panipat'), (N'Haryana', N'Ambala'), (N'Haryana', N'Karnal'),
    (N'Haryana', N'Hisar'), (N'Haryana', N'Rohtak'), (N'Haryana', N'Sonipat'), (N'Haryana', N'Panchkula'), (N'Haryana', N'Yamunanagar'),
    (N'Haryana', N'Bahadurgarh'), (N'Haryana', N'Rewari'),
    (N'Himachal Pradesh', N'Shimla'), (N'Himachal Pradesh', N'Dharamshala'), (N'Himachal Pradesh', N'Solan'), (N'Himachal Pradesh', N'Mandi'),
    (N'Himachal Pradesh', N'Baddi'), (N'Himachal Pradesh', N'Kullu'), (N'Himachal Pradesh', N'Manali'),
    (N'Jammu and Kashmir', N'Srinagar'), (N'Jammu and Kashmir', N'Jammu'), (N'Jammu and Kashmir', N'Anantnag'), (N'Jammu and Kashmir', N'Baramulla'),
    (N'Jammu and Kashmir', N'Kathua'),
    (N'Jharkhand', N'Ranchi'), (N'Jharkhand', N'Jamshedpur'), (N'Jharkhand', N'Dhanbad'), (N'Jharkhand', N'Bokaro Steel City'),
    (N'Jharkhand', N'Hazaribagh'), (N'Jharkhand', N'Deoghar'),
    (N'Karnataka', N'Bengaluru'), (N'Karnataka', N'Mysuru'), (N'Karnataka', N'Mangaluru'), (N'Karnataka', N'Hubballi'), (N'Karnataka', N'Dharwad'),
    (N'Karnataka', N'Belagavi'), (N'Karnataka', N'Kalaburagi'), (N'Karnataka', N'Ballari'), (N'Karnataka', N'Davanagere'), (N'Karnataka', N'Shivamogga'),
    (N'Karnataka', N'Tumakuru'), (N'Karnataka', N'Udupi'),
    (N'Kerala', N'Thiruvananthapuram'), (N'Kerala', N'Kochi'), (N'Kerala', N'Kozhikode'), (N'Kerala', N'Thrissur'), (N'Kerala', N'Kollam'),
    (N'Kerala', N'Kannur'), (N'Kerala', N'Palakkad'), (N'Kerala', N'Alappuzha'), (N'Kerala', N'Kottayam'), (N'Kerala', N'Malappuram'),
    (N'Ladakh', N'Leh'), (N'Ladakh', N'Kargil'),
    (N'Lakshadweep', N'Kavaratti'),
    (N'Madhya Pradesh', N'Bhopal'), (N'Madhya Pradesh', N'Indore'), (N'Madhya Pradesh', N'Jabalpur'), (N'Madhya Pradesh', N'Gwalior'),
    (N'Madhya Pradesh', N'Ujjain'), (N'Madhya Pradesh', N'Sagar'), (N'Madhya Pradesh', N'Rewa'), (N'Madhya Pradesh', N'Satna'),
    (N'Madhya Pradesh', N'Ratlam'), (N'Madhya Pradesh', N'Dewas'),
    (N'Maharashtra', N'Mumbai'), (N'Maharashtra', N'Pune'), (N'Maharashtra', N'Nagpur'), (N'Maharashtra', N'Thane'), (N'Maharashtra', N'Navi Mumbai'),
    (N'Maharashtra', N'Pimpri-Chinchwad'), (N'Maharashtra', N'Nashik'), (N'Maharashtra', N'Aurangabad'), (N'Maharashtra', N'Solapur'),
    (N'Maharashtra', N'Kolhapur'), (N'Maharashtra', N'Amravati'), (N'Maharashtra', N'Nanded'), (N'Maharashtra', N'Sangli'),
    (N'Maharashtra', N'Jalgaon'), (N'Maharashtra', N'Akola'), (N'Maharashtra', N'Latur'), (N'Maharashtra', N'Ahmednagar'),
    (N'Maharashtra', N'Kalyan'), (N'Maharashtra', N'Vasai-Virar'), (N'Maharashtra', N'Panvel'),
    (N'Manipur', N'Imphal'), (N'Manipur', N'Thoubal'), (N'Manipur', N'Churachandpur'),
    (N'Meghalaya', N'Shillong'), (N'Meghalaya', N'Tura'), (N'Meghalaya', N'Jowai'),
    (N'Mizoram', N'Aizawl'), (N'Mizoram', N'Lunglei'),
    (N'Nagaland', N'Kohima'), (N'Nagaland', N'Dimapur'), (N'Nagaland', N'Mokokchung'),
    (N'Odisha', N'Bhubaneswar'), (N'Odisha', N'Cuttack'), (N'Odisha', N'Rourkela'), (N'Odisha', N'Berhampur'), (N'Odisha', N'Sambalpur'),
    (N'Odisha', N'Puri'), (N'Odisha', N'Balasore'),
    (N'Puducherry', N'Puducherry'), (N'Puducherry', N'Karaikal'), (N'Puducherry', N'Mahe'), (N'Puducherry', N'Yanam'),
    (N'Punjab', N'Ludhiana'), (N'Punjab', N'Amritsar'), (N'Punjab', N'Jalandhar'), (N'Punjab', N'Patiala'), (N'Punjab', N'Bathinda'),
    (N'Punjab', N'Mohali'), (N'Punjab', N'Hoshiarpur'), (N'Punjab', N'Pathankot'), (N'Punjab', N'Moga'),
    (N'Rajasthan', N'Jaipur'), (N'Rajasthan', N'Jodhpur'), (N'Rajasthan', N'Udaipur'), (N'Rajasthan', N'Kota'), (N'Rajasthan', N'Ajmer'),
    (N'Rajasthan', N'Bikaner'), (N'Rajasthan', N'Bhilwara'), (N'Rajasthan', N'Alwar'), (N'Rajasthan', N'Sikar'), (N'Rajasthan', N'Bharatpur'),
    (N'Rajasthan', N'Bhiwadi'), (N'Rajasthan', N'Neemrana'),
    (N'Sikkim', N'Gangtok'), (N'Sikkim', N'Namchi'),
    (N'Tamil Nadu', N'Chennai'), (N'Tamil Nadu', N'Coimbatore'), (N'Tamil Nadu', N'Madurai'), (N'Tamil Nadu', N'Tiruchirappalli'),
    (N'Tamil Nadu', N'Salem'), (N'Tamil Nadu', N'Tirunelveli'), (N'Tamil Nadu', N'Tiruppur'), (N'Tamil Nadu', N'Vellore'),
    (N'Tamil Nadu', N'Erode'), (N'Tamil Nadu', N'Thoothukudi'), (N'Tamil Nadu', N'Hosur'), (N'Tamil Nadu', N'Kanchipuram'),
    (N'Telangana', N'Hyderabad'), (N'Telangana', N'Secunderabad'), (N'Telangana', N'Warangal'), (N'Telangana', N'Karimnagar'),
    (N'Telangana', N'Nizamabad'), (N'Telangana', N'Khammam'),
    (N'Tripura', N'Agartala'), (N'Tripura', N'Dharmanagar'),
    (N'Uttar Pradesh', N'Lucknow'), (N'Uttar Pradesh', N'Noida'), (N'Uttar Pradesh', N'Greater Noida'), (N'Uttar Pradesh', N'Ghaziabad'),
    (N'Uttar Pradesh', N'Kanpur'), (N'Uttar Pradesh', N'Agra'), (N'Uttar Pradesh', N'Varanasi'), (N'Uttar Pradesh', N'Prayagraj'),
    (N'Uttar Pradesh', N'Meerut'), (N'Uttar Pradesh', N'Aligarh'), (N'Uttar Pradesh', N'Bareilly'), (N'Uttar Pradesh', N'Moradabad'),
    (N'Uttar Pradesh', N'Gorakhpur'), (N'Uttar Pradesh', N'Jhansi'), (N'Uttar Pradesh', N'Mathura'), (N'Uttar Pradesh', N'Saharanpur'),
    (N'Uttarakhand', N'Dehradun'), (N'Uttarakhand', N'Haridwar'), (N'Uttarakhand', N'Roorkee'), (N'Uttarakhand', N'Haldwani'),
    (N'Uttarakhand', N'Rudrapur'), (N'Uttarakhand', N'Rishikesh'), (N'Uttarakhand', N'Nainital'),
    (N'West Bengal', N'Kolkata'), (N'West Bengal', N'Howrah'), (N'West Bengal', N'Durgapur'), (N'West Bengal', N'Asansol'),
    (N'West Bengal', N'Siliguri'), (N'West Bengal', N'Kharagpur'), (N'West Bengal', N'Haldia'), (N'West Bengal', N'Bardhaman')
) AS c (StateName, City)
JOIN dbo.States st ON st.Name = c.StateName
WHERE NOT EXISTS (SELECT 1 FROM dbo.Cities x WHERE x.StateId = st.Id AND x.Name = c.City);

-- The cities companies already use, so a company's saved city is in the list when it is edited.
INSERT dbo.Cities (StateId, Name)
SELECT DISTINCT st.Id, LTRIM(RTRIM(cu.City))
FROM dbo.Customers cu
JOIN dbo.States st ON st.Name = LTRIM(RTRIM(cu.State))
WHERE NULLIF(LTRIM(RTRIM(cu.City)), N'') IS NOT NULL
  AND LEN(LTRIM(RTRIM(cu.City))) <= 100
  AND NOT EXISTS (SELECT 1 FROM dbo.Cities x WHERE x.StateId = st.Id AND x.Name = LTRIM(RTRIM(cu.City)));
GO
