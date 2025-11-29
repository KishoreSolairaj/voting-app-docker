const express = require('express');
const {Pool} = require('pg');

const pool = new  Pool ({
  host: 'postgres',
  port: 5432,
  user: 'postgres',
  password: 'postgres',
  database: 'voting',
})

const app = express();
const PORT = 3000;

app.use(express.static('public'))

app.get('/votes',async(req,res)=>{
    try{
        const result = await pool.query("select * from votes;")
        res.json(result.rows)

    }catch(err){
        console.log(err);
        res.status(500).json({"error":"DB ERROR"})
    }

})


app.listen(PORT,()=>{
    console.log(`listen in ${PORT}`)
})