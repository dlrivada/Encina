```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method              | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error    | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |------------ |----------:|---------:|----------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     | 3           | 106.13 ns | 0.443 ns |  0.293 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 3           | 458.27 ns | 6.896 ns |  4.561 ns |  4.32 |    0.04 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 3           | 534.26 ns | 1.857 ns |  1.229 ns |  5.03 |    0.02 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 3           | 449.47 ns | 3.649 ns |  2.171 ns |  4.23 |    0.02 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 3           | 191.56 ns | 2.376 ns |  1.572 ns |  1.80 |    0.01 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     | 3           | 133.57 ns | 5.680 ns |  3.757 ns |  1.26 |    0.03 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 3           | 238.43 ns | 1.106 ns |  0.579 ns |  2.25 |    0.01 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 3           | 192.65 ns | 1.315 ns |  0.783 ns |  1.82 |    0.01 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     | 3           |  67.29 ns | 0.464 ns |  0.276 ns |  0.63 |    0.00 | 0.0076 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     | 3           |  81.81 ns | 0.455 ns |  0.301 ns |  0.77 |    0.00 | 0.0076 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     | 3           | 110.32 ns | 7.590 ns |  5.020 ns |  1.04 |    0.05 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 3           | 609.75 ns | 5.409 ns |  3.578 ns |  5.75 |    0.04 | 0.0229 |     384 B |        1.71 |
|                     |            |                |             |             |           |          |           |       |         |        |           |             |
| Email_Partial       | MediumRun  | 15             | 2           | 10          | 112.52 ns | 2.988 ns |  4.472 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | MediumRun  | 15             | 2           | 10          | 444.36 ns | 2.665 ns |  3.989 ns |  3.96 |    0.16 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | MediumRun  | 15             | 2           | 10          | 536.92 ns | 8.624 ns | 12.908 ns |  4.78 |    0.22 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | MediumRun  | 15             | 2           | 10          | 435.25 ns | 4.006 ns |  5.872 ns |  3.87 |    0.16 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | MediumRun  | 15             | 2           | 10          | 196.29 ns | 4.470 ns |  6.552 ns |  1.75 |    0.09 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | MediumRun  | 15             | 2           | 10          | 133.75 ns | 1.768 ns |  2.646 ns |  1.19 |    0.05 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | MediumRun  | 15             | 2           | 10          | 234.38 ns | 1.361 ns |  1.908 ns |  2.09 |    0.08 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | MediumRun  | 15             | 2           | 10          | 195.81 ns | 1.427 ns |  1.954 ns |  1.74 |    0.07 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | MediumRun  | 15             | 2           | 10          |  68.64 ns | 0.757 ns |  1.061 ns |  0.61 |    0.03 | 0.0076 |     128 B |        0.57 |
| Email_Short         | MediumRun  | 15             | 2           | 10          |  80.68 ns | 1.338 ns |  1.962 ns |  0.72 |    0.03 | 0.0076 |     128 B |        0.57 |
| Email_Long          | MediumRun  | 15             | 2           | 10          | 121.96 ns | 1.996 ns |  2.987 ns |  1.09 |    0.05 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | MediumRun  | 15             | 2           | 10          | 635.42 ns | 3.457 ns |  5.174 ns |  5.66 |    0.23 | 0.0229 |     384 B |        1.71 |
