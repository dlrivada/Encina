```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method              | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error    | StdDev   | Median    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |------------ |----------:|---------:|---------:|----------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     | 3           | 100.54 ns | 0.377 ns | 0.249 ns | 100.55 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 3           | 439.58 ns | 1.506 ns | 0.896 ns | 439.45 ns |  4.37 |    0.01 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 3           | 515.87 ns | 2.082 ns | 1.377 ns | 516.29 ns |  5.13 |    0.02 | 0.0057 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 3           | 422.65 ns | 1.123 ns | 0.743 ns | 422.38 ns |  4.20 |    0.01 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 3           | 191.66 ns | 0.727 ns | 0.433 ns | 191.68 ns |  1.91 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     | 3           | 121.36 ns | 0.628 ns | 0.415 ns | 121.43 ns |  1.21 |    0.00 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 3           | 233.66 ns | 0.772 ns | 0.511 ns | 233.63 ns |  2.32 |    0.01 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 3           | 178.14 ns | 0.530 ns | 0.351 ns | 178.19 ns |  1.77 |    0.01 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     | 3           |  60.77 ns | 0.125 ns | 0.083 ns |  60.79 ns |  0.60 |    0.00 | 0.0014 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     | 3           |  70.96 ns | 0.234 ns | 0.139 ns |  71.03 ns |  0.71 |    0.00 | 0.0014 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     | 3           | 113.26 ns | 0.378 ns | 0.225 ns | 113.23 ns |  1.13 |    0.00 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 3           | 566.48 ns | 2.269 ns | 1.350 ns | 566.10 ns |  5.63 |    0.02 | 0.0038 |     384 B |        1.71 |
|                     |            |                |             |             |           |          |          |           |       |         |        |           |             |
| Email_Partial       | MediumRun  | 15             | 2           | 10          | 101.61 ns | 0.424 ns | 0.634 ns | 101.59 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | MediumRun  | 15             | 2           | 10          | 433.88 ns | 0.910 ns | 1.306 ns | 434.12 ns |  4.27 |    0.03 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | MediumRun  | 15             | 2           | 10          | 510.59 ns | 1.308 ns | 1.876 ns | 509.96 ns |  5.02 |    0.04 | 0.0057 |     544 B |        2.43 |
| SSN_Partial         | MediumRun  | 15             | 2           | 10          | 422.84 ns | 1.843 ns | 2.759 ns | 423.62 ns |  4.16 |    0.04 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | MediumRun  | 15             | 2           | 10          | 192.45 ns | 0.255 ns | 0.366 ns | 192.43 ns |  1.89 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | MediumRun  | 15             | 2           | 10          | 124.16 ns | 1.691 ns | 2.315 ns | 124.21 ns |  1.22 |    0.02 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | MediumRun  | 15             | 2           | 10          | 234.68 ns | 0.561 ns | 0.822 ns | 234.53 ns |  2.31 |    0.02 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | MediumRun  | 15             | 2           | 10          | 176.56 ns | 0.714 ns | 1.024 ns | 176.72 ns |  1.74 |    0.01 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | MediumRun  | 15             | 2           | 10          |  61.50 ns | 0.731 ns | 1.049 ns |  60.79 ns |  0.61 |    0.01 | 0.0014 |     128 B |        0.57 |
| Email_Short         | MediumRun  | 15             | 2           | 10          |  71.04 ns | 0.115 ns | 0.161 ns |  71.04 ns |  0.70 |    0.00 | 0.0014 |     128 B |        0.57 |
| Email_Long          | MediumRun  | 15             | 2           | 10          | 112.84 ns | 0.317 ns | 0.445 ns | 112.72 ns |  1.11 |    0.01 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | MediumRun  | 15             | 2           | 10          | 561.41 ns | 1.101 ns | 1.614 ns | 561.31 ns |  5.53 |    0.04 | 0.0038 |     384 B |        1.71 |
