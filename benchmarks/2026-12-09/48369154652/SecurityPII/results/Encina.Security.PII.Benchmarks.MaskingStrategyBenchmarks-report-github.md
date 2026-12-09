```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.72 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  54.05 ns |  2.020 ns | 1.336 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 244.16 ns |  2.979 ns | 1.773 ns |  4.52 |    0.11 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 300.98 ns |  8.585 ns | 5.678 ns |  5.57 |    0.16 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 246.94 ns |  5.629 ns | 2.944 ns |  4.57 |    0.12 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 106.76 ns |  5.124 ns | 3.389 ns |  1.98 |    0.08 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  62.63 ns |  2.880 ns | 1.905 ns |  1.16 |    0.04 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 129.67 ns |  5.082 ns | 3.361 ns |  2.40 |    0.08 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 101.47 ns |  3.369 ns | 2.005 ns |  1.88 |    0.06 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  39.72 ns |  0.501 ns | 0.298 ns |  0.74 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  39.93 ns |  1.015 ns | 0.531 ns |  0.74 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  58.61 ns |  4.312 ns | 2.852 ns |  1.08 |    0.06 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 341.16 ns | 10.000 ns | 6.614 ns |  6.32 |    0.19 | 0.0229 |     384 B |        1.71 |
|                     |            |                |             |           |           |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  51.39 ns | 24.563 ns | 1.346 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 221.86 ns | 81.243 ns | 4.453 ns |  4.32 |    0.12 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 270.98 ns | 39.581 ns | 2.170 ns |  5.28 |    0.13 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 232.79 ns | 47.681 ns | 2.614 ns |  4.53 |    0.11 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           |  98.92 ns | 16.606 ns | 0.910 ns |  1.93 |    0.05 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  57.78 ns |  3.144 ns | 0.172 ns |  1.12 |    0.03 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 122.09 ns | 18.739 ns | 1.027 ns |  2.38 |    0.06 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           |  96.81 ns | 11.141 ns | 0.611 ns |  1.88 |    0.04 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  37.63 ns |  2.833 ns | 0.155 ns |  0.73 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  37.90 ns |  7.275 ns | 0.399 ns |  0.74 |    0.02 | 0.0076 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  56.73 ns | 11.097 ns | 0.608 ns |  1.10 |    0.03 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 341.60 ns | 35.200 ns | 1.929 ns |  6.65 |    0.16 | 0.0229 |     384 B |        1.71 |
