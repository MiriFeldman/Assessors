using BL.Api;
using BL.Models;
using DAL.Api;
using DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BL.Services
{
    public class BLApplicationsService : IBLApplications
    {
        IDal dal;
        public BLApplicationsService(IDal dal)
        {
            this.dal = dal; 
        }
        #region GetAll
        public List<BLApplications> GetAll()
        {
            var AList = dal.Applications.GetApplications();
            List<BLApplications> list = new();
            AList.ForEach(a => list.Add(Cast.applicationTobl(a)));
            return list;
        }
        #endregion

        #region GetById
        public BLApplications GetById(int id)
        {
            var AList = dal.Applications.GetApplications();
            var o = AList.Find(x => x.ApplicationId == id);
            return Cast.applicationTobl(o);

        }
        #endregion

        public int GetCode()
        {
            var list = dal.Applications.GetApplications();
            if (list != null)
            {

                var code = list[list.Count() - 1].ApplicationId;
                return ++code;
            }
            else return 1000;
        }

        #region Add


        public async Task<BLAssessor> Add(BlFull full, int code)
        {

            full.application.ApplicationId = code;
            // מציאת שמאים פנויים
            var list = dal.Assessors.GetAssessorsSimple().FindAll(x => (x.Available && !x.IsManager));
            //מה קורה כשאין שמאי פנוי 
            int ind = 0;
            BLAssessor b = new BLAssessor();

            if (list.Count()>0) {
            
            Random r = new Random();
             ind = r.Next(0, list.Count());
              b = Cast.assessorTobl(list[ind]);

                b.NumOfCustomers = b.NumOfCustomers + 1;
                if (b.NumOfCustomers == ConstantCls.NumCustomer)
                { b.Available = false; }
                full.application.AssessorId = b.AssessorId;

                full.application.ApplicationStatus = ConstantCls.Assessor;
            }
            else
            {
                full.application.AssessorId = null;
                full.application.ApplicationStatus = ConstantCls.Start;
            }
            try { 
            await  dal.Applications.Add(Cast.applicationTodal(full.application));
            }
            catch (Exception ex) {
                throw new Exception("fail");
            }
            full.apartment.ApartmentId = code;
            full.apartment.CustomerId = full.customer.CustomerId;

            Customer? c = dal.Customers.GetCustomers().Find(x => x.CustomerId == full.customer.CustomerId);
            if (c == null) { 
                try
                {
                    await dal.Customers.Add(Cast.customerTodal((full.customer)));
                }
                catch{
                    dal.Applications.Delete(code);
                    throw new Exception("fail");

                }
            }
            /////////////////////////

            try
            {
                await dal.ApartmentDetails.Add(Cast.apartmentDetailsTodal(full.apartment));
            }
            catch {
                dal.Applications.Delete(code);
                var cc = Cast.customerTodal((full.customer));
                dal.Customers.Delete(cc.CustomerId);
                throw new Exception("fail");
            }
            try
            {
                await dal.Assessments.Add(code);
            }
            catch
            {
                dal.Applications.Delete(code);
                var cc = Cast.customerTodal((full.customer));
                dal.Customers.Delete(cc.CustomerId);
                dal.ApartmentDetails.Delete(code);
                throw new Exception("fail");
            }
            if (list.Count() > 0) { 
            try
            {
                dal.Assessors.Update(Cast.assessorTodal(b));
            }
            catch
            {
                    dal.Applications.Delete(code);
                    var cc = Cast.customerTodal((full.customer));
                    dal.Customers.Delete(cc.CustomerId);
                    dal.ApartmentDetails.Delete(code);
                    dal.Assessments.Delete(code);
                    throw new Exception("fail");
}
            return (Cast.assessorTobl(list[ind]));
                
            }
            return b;
        }

        #endregion

        #region Update

        public void Update(BLApplications application)
        {
            application.ApplicationStatus = application.ApplicationStatus+1;
            if(application.ApplicationStatus  == 13) { 
               Assessor? a =  dal.Assessors.GetAssessors().Find(x=> x.AssessorId == application.AssessorId);
                a.Available = true;
                a.NumOfCustomers = a.NumOfCustomers-1;
                dal.Assessors.Update(a);
              MatchAssessor(a);
            }
            dal.Applications.Update(Cast.applicationTodal(application));
        }

        #endregion

        public void MatchAssessor(Assessor a)
        {
            Application? app = dal.Applications.GetApplications()
                .Where(x => x.AssessorId == null)
                .OrderBy(x => x.ApplicationDate)
                .FirstOrDefault();

            if (app != null)
            {
                app.AssessorId = a.AssessorId;
                a.NumOfCustomers = a.NumOfCustomers++;
                if (a.NumOfCustomers == 5)
                    a.Available = false;
                dal.Assessors.Update(a);
                dal.Applications.Update(app);
                   
            }
        }

        #region Delete

        public void Delete(int a)
        {
            dal.Applications.Delete(a);
        }

        #endregion

      


    }
}   

