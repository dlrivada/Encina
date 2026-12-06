```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.35GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.38 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method              | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     | 3           |  50.81 ns |  2.016 ns |  1.333 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 3           | 247.58 ns |  7.739 ns |  4.606 ns |  4.88 |    0.15 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 3           | 290.12 ns | 12.931 ns |  8.553 ns |  5.71 |    0.21 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 3           | 235.26 ns | 13.598 ns |  8.994 ns |  4.63 |    0.20 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 3           |  94.46 ns |  1.772 ns |  1.054 ns |  1.86 |    0.05 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     | 3           |  59.27 ns |  2.701 ns |  1.786 ns |  1.17 |    0.04 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 3           | 122.46 ns |  3.828 ns |  2.532 ns |  2.41 |    0.08 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 3           |  94.87 ns |  2.884 ns |  1.907 ns |  1.87 |    0.06 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     | 3           |  37.00 ns |  0.870 ns |  0.518 ns |  0.73 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     | 3           |  37.70 ns |  1.122 ns |  0.668 ns |  0.74 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     | 3           |  53.99 ns |  1.158 ns |  0.689 ns |  1.06 |    0.03 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 3           | 358.92 ns |  5.931 ns |  3.530 ns |  7.07 |    0.19 | 0.0229 |     384 B |        1.71 |
|                     |            |                |             |             |           |           |           |       |         |        |           |             |
| Email_Partial       | MediumRun  | 15             | 2           | 10          |  50.49 ns |  0.785 ns |  1.151 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | MediumRun  | 15             | 2           | 10          | 246.16 ns |  3.770 ns |  5.526 ns |  4.88 |    0.15 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | MediumRun  | 15             | 2           | 10          | 289.23 ns |  6.717 ns | 10.054 ns |  5.73 |    0.23 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | MediumRun  | 15             | 2           | 10          | 230.74 ns |  3.731 ns |  5.351 ns |  4.57 |    0.14 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | MediumRun  | 15             | 2           | 10          |  97.78 ns |  2.170 ns |  3.247 ns |  1.94 |    0.08 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | MediumRun  | 15             | 2           | 10          |  55.06 ns |  0.595 ns |  0.872 ns |  1.09 |    0.03 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | MediumRun  | 15             | 2           | 10          | 113.75 ns |  1.603 ns |  2.349 ns |  2.25 |    0.07 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | MediumRun  | 15             | 2           | 10          |  91.70 ns |  1.375 ns |  2.058 ns |  1.82 |    0.06 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | MediumRun  | 15             | 2           | 10          |  36.73 ns |  0.710 ns |  1.018 ns |  0.73 |    0.03 | 0.0076 |     128 B |        0.57 |
| Email_Short         | MediumRun  | 15             | 2           | 10          |  36.79 ns |  0.619 ns |  0.888 ns |  0.73 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Long          | MediumRun  | 15             | 2           | 10          |  52.12 ns |  0.628 ns |  0.921 ns |  1.03 |    0.03 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | MediumRun  | 15             | 2           | 10          | 351.09 ns |  7.157 ns | 10.033 ns |  6.96 |    0.25 | 0.0229 |     384 B |        1.71 |
