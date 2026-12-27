```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.53 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method              | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error    | StdDev    | Median    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |------------ |----------:|---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     | 3           |  95.37 ns | 0.981 ns |  0.584 ns |  95.21 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 3           | 425.51 ns | 2.924 ns |  1.529 ns | 425.63 ns |  4.46 |    0.03 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 3           | 498.92 ns | 3.647 ns |  2.412 ns | 499.11 ns |  5.23 |    0.04 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 3           | 416.74 ns | 3.670 ns |  2.427 ns | 416.33 ns |  4.37 |    0.04 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 3           | 177.55 ns | 1.740 ns |  1.151 ns | 177.43 ns |  1.86 |    0.02 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     | 3           | 123.88 ns | 0.754 ns |  0.499 ns | 123.76 ns |  1.30 |    0.01 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 3           | 223.70 ns | 2.042 ns |  1.351 ns | 223.56 ns |  2.35 |    0.02 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 3           | 186.04 ns | 2.849 ns |  1.885 ns | 186.16 ns |  1.95 |    0.02 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     | 3           |  66.75 ns | 0.410 ns |  0.244 ns |  66.79 ns |  0.70 |    0.00 | 0.0076 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     | 3           |  76.10 ns | 0.801 ns |  0.530 ns |  76.16 ns |  0.80 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     | 3           | 111.61 ns | 2.032 ns |  1.063 ns | 111.63 ns |  1.17 |    0.01 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 3           | 581.71 ns | 4.236 ns |  2.521 ns | 581.13 ns |  6.10 |    0.04 | 0.0229 |     384 B |        1.71 |
|                     |            |                |             |             |           |          |           |           |       |         |        |           |             |
| Email_Partial       | MediumRun  | 15             | 2           | 10          |  99.18 ns | 1.930 ns |  2.829 ns |  97.63 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | MediumRun  | 15             | 2           | 10          | 432.69 ns | 3.586 ns |  5.367 ns | 432.17 ns |  4.37 |    0.13 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | MediumRun  | 15             | 2           | 10          | 520.42 ns | 5.570 ns |  8.164 ns | 522.43 ns |  5.25 |    0.17 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | MediumRun  | 15             | 2           | 10          | 414.54 ns | 8.877 ns | 13.287 ns | 409.94 ns |  4.18 |    0.18 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | MediumRun  | 15             | 2           | 10          | 178.52 ns | 3.533 ns |  4.953 ns | 181.36 ns |  1.80 |    0.07 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | MediumRun  | 15             | 2           | 10          | 121.99 ns | 1.930 ns |  2.706 ns | 123.35 ns |  1.23 |    0.04 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | MediumRun  | 15             | 2           | 10          | 215.74 ns | 1.063 ns |  1.558 ns | 215.59 ns |  2.18 |    0.06 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | MediumRun  | 15             | 2           | 10          | 180.22 ns | 0.777 ns |  1.163 ns | 179.70 ns |  1.82 |    0.05 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | MediumRun  | 15             | 2           | 10          |  60.73 ns | 0.267 ns |  0.391 ns |  60.76 ns |  0.61 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Short         | MediumRun  | 15             | 2           | 10          |  72.40 ns | 0.310 ns |  0.464 ns |  72.41 ns |  0.73 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Long          | MediumRun  | 15             | 2           | 10          | 109.89 ns | 6.377 ns |  9.347 ns | 118.09 ns |  1.11 |    0.10 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | MediumRun  | 15             | 2           | 10          | 598.86 ns | 6.751 ns |  9.896 ns | 596.94 ns |  6.04 |    0.20 | 0.0229 |     384 B |        1.71 |
