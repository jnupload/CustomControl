using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.IO;

namespace CustomControl
{
    /// <summary>
    /// Json工具类，线程不安全，自动根据当前项目名创建Json文件
    /// 未实现根据路径自动创建文件夹
    /// </summary>
    public class MyJson
    {
        FileStream jsonFile;
        StreamWriter writer;
        StreamReader reader;

        public MyJson(string jsonFilePath)
        {
            jsonFile = new FileStream(jsonFilePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
            writer = new StreamWriter(jsonFile);
            reader = new StreamReader(jsonFile);
        }

        //应用退出时资源已被VM关闭，无需手动释放
        //~MyJson()
        //{
        //    writer.Dispose();
        //    reader.Dispose();
        //    jsonFile.Dispose();
        //}

        public void Close()
        {
            reader?.Close();
            try
            {
                writer?.Close();
            }
            catch (Exception ex)
            {

            }
            jsonFile?.Close();
            reader?.Dispose(); 
            try
            {
                writer?.Dispose();
            }
            catch (Exception ex)
            {

            }
            jsonFile?.Dispose();
            writer = null;
            reader = null;
            jsonFile = null;
        }

        /// <summary>
        /// 插入数据，有此属性则更新，无此属性则添加，若文件无法解析，则创建新的空白文件并插入数据
        /// </summary>
        /// <param name="key">Json类的属性名</param>
        /// <param name="value">Json类的属性值</param>
        public void InsertValue(string key, JToken value)
        {
            if (key == null) return;

            jsonFile.Position = 0;
            string resultString = reader.ReadToEnd();

            JObject jObject = null;
            try
            {
                jObject = JsonConvert.DeserializeObject<JObject>(resultString);
            }
            catch (Exception)
            {
                jObject = new JObject();
            }
            finally
            {
                if (jObject == null) jObject = new JObject();
            }

            if (jObject.Property(key) != null)
            {
                //JObject[key]的HasValues方法可以判断属性是否为数组、集合、其他类等有 子元素 的项
                if (jObject[key].ToString() != value.ToString())
                {
                    jObject[key] = value;
                }
                else
                {
                    return;//新旧值相同不写入
                }
            }
            else
            {
                jObject.Add(key, value);
            }

            string requestString = JsonConvert.SerializeObject(jObject, Formatting.Indented);

            jsonFile.SetLength(0);//设置流的长度为0，删除流的旧信息，防止新数据流短于旧数据，会有剩余数据不被覆盖
            writer.Write(requestString);
            writer.Flush();
        }

        /// <summary>
        /// 读取数据，JObject[key]的HasValues方法可以判断属性是否为数组、集合、其他类等有子元素的项，
        /// 若文件无法解析或无此属性，则返回null，若存在此属性且属性值为null或空字符串，则返回空字符串
        /// </summary>
        /// <param name="key">Json类的属性名</param>
        /// <returns>若文件无法解析或无此属性，则返回null，若存在此属性且属性值为null或空字符串，则返回空字符串</returns>
        public string ReadValue(string key)
        {
            if (key == null) return null;

            string temp = null;

            jsonFile.Position = 0;
            string resultString = reader.ReadToEnd();

            JObject jObject = null;
            try
            {
                jObject = JsonConvert.DeserializeObject<JObject>(resultString);
            }
            catch (Exception)
            {

            }

            if (jObject?.Property(key) != null)
            {
                temp = jObject[key].ToString();
            }

            return temp;
        }

        /// <summary>
        /// 删除数据
        /// </summary>
        /// <param name="key">Json类的属性名</param>
        /// <returns>如果删除成功返回true，如果文件无法解析或无此属性返回false</returns>
        public bool DeleteProperty(string key)
        {
            bool IsSuccess = false;

            jsonFile.Position = 0;
            string resultString = reader.ReadToEnd();

            JObject jObject = null;
            try
            {
                jObject = JsonConvert.DeserializeObject<JObject>(resultString);
            }
            catch (Exception)
            {

            }

            if (jObject?.Property(key) != null)
            {
                jObject.Remove(key);
                string requestString = JsonConvert.SerializeObject(jObject, Formatting.Indented);

                jsonFile.SetLength(0);
                writer.Write(requestString);
                writer.Flush();

                IsSuccess = true;
            }
            return IsSuccess;
        }

        /// <summary>
        /// 清除所有数据
        /// </summary>
        public void DeleteAllProperty()
        {
            string requestString = JsonConvert.SerializeObject(new JObject(), Formatting.Indented);

            jsonFile.SetLength(0);
            writer.Write(requestString);
            writer.Flush();
        }
    }
}
