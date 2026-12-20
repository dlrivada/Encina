```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.72 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method              | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |------------ |----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     | 3           |  99.95 ns | 0.826 ns | 0.546 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 3           | 434.15 ns | 1.559 ns | 1.031 ns |  4.34 |    0.02 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 3           | 518.66 ns | 1.421 ns | 0.940 ns |  5.19 |    0.03 | 0.0057 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 3           | 420.07 ns | 0.634 ns | 0.332 ns |  4.20 |    0.02 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 3           | 190.44 ns | 1.173 ns | 0.776 ns |  1.91 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     | 3           | 120.23 ns | 0.887 ns | 0.586 ns |  1.20 |    0.01 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 3           | 231.40 ns | 0.840 ns | 0.556 ns |  2.32 |    0.01 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 3           | 174.16 ns | 0.772 ns | 0.511 ns |  1.74 |    0.01 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     | 3           |  62.03 ns | 0.355 ns | 0.235 ns |  0.62 |    0.00 | 0.0014 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     | 3           |  70.50 ns | 0.428 ns | 0.255 ns |  0.71 |    0.00 | 0.0014 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     | 3           | 110.37 ns | 0.822 ns | 0.544 ns |  1.10 |    0.01 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 3           | 558.66 ns | 1.389 ns | 0.919 ns |  5.59 |    0.03 | 0.0038 |     384 B |        1.71 |
|                     |            |                |             |             |           |          |          |       |         |        |           |             |
| Email_Partial       | MediumRun  | 15             | 2           | 10          | 100.11 ns | 0.585 ns | 0.858 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | MediumRun  | 15             | 2           | 10          | 429.79 ns | 1.011 ns | 1.513 ns |  4.29 |    0.04 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | MediumRun  | 15             | 2           | 10          | 504.72 ns | 0.902 ns | 1.322 ns |  5.04 |    0.04 | 0.0057 |     544 B |        2.43 |
| SSN_Partial         | MediumRun  | 15             | 2           | 10          | 417.47 ns | 0.836 ns | 1.199 ns |  4.17 |    0.04 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | MediumRun  | 15             | 2           | 10          | 189.61 ns | 0.822 ns | 1.231 ns |  1.89 |    0.02 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | MediumRun  | 15             | 2           | 10          | 119.20 ns | 1.210 ns | 1.773 ns |  1.19 |    0.02 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | MediumRun  | 15             | 2           | 10          | 229.38 ns | 0.686 ns | 1.006 ns |  2.29 |    0.02 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | MediumRun  | 15             | 2           | 10          | 173.16 ns | 0.874 ns | 1.281 ns |  1.73 |    0.02 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | MediumRun  | 15             | 2           | 10          |  60.88 ns | 0.636 ns | 0.933 ns |  0.61 |    0.01 | 0.0014 |     128 B |        0.57 |
| Email_Short         | MediumRun  | 15             | 2           | 10          |  69.61 ns | 0.258 ns | 0.386 ns |  0.70 |    0.01 | 0.0014 |     128 B |        0.57 |
| Email_Long          | MediumRun  | 15             | 2           | 10          | 107.30 ns | 0.642 ns | 0.961 ns |  1.07 |    0.01 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | MediumRun  | 15             | 2           | 10          | 557.62 ns | 0.849 ns | 1.162 ns |  5.57 |    0.05 | 0.0038 |     384 B |        1.71 |
