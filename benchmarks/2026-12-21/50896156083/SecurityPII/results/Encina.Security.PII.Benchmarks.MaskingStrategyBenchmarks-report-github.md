```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     |  74.44 ns |  0.105 ns | 0.055 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 342.49 ns |  1.152 ns | 0.762 ns |  4.60 |    0.01 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 410.21 ns |  1.572 ns | 1.040 ns |  5.51 |    0.01 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 330.04 ns |  1.103 ns | 0.730 ns |  4.43 |    0.01 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 146.33 ns |  0.752 ns | 0.498 ns |  1.97 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     |  87.28 ns |  0.242 ns | 0.144 ns |  1.17 |    0.00 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 181.26 ns |  0.608 ns | 0.362 ns |  2.44 |    0.00 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 136.52 ns |  0.332 ns | 0.219 ns |  1.83 |    0.00 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  44.73 ns |  0.120 ns | 0.063 ns |  0.60 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  53.92 ns |  0.204 ns | 0.135 ns |  0.72 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     |  79.32 ns |  0.201 ns | 0.133 ns |  1.07 |    0.00 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 457.97 ns |  8.218 ns | 5.436 ns |  6.15 |    0.07 | 0.0043 |     384 B |        1.71 |
|                     |            |                |             |           |           |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           |  74.50 ns |  4.768 ns | 0.261 ns |  1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 342.92 ns | 56.625 ns | 3.104 ns |  4.60 |    0.04 | 0.0062 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 404.34 ns | 17.897 ns | 0.981 ns |  5.43 |    0.02 | 0.0062 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 328.75 ns |  2.553 ns | 0.140 ns |  4.41 |    0.01 | 0.0062 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 148.95 ns |  5.127 ns | 0.281 ns |  2.00 |    0.01 | 0.0033 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           |  88.16 ns |  2.390 ns | 0.131 ns |  1.18 |    0.00 | 0.0038 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 181.25 ns |  6.686 ns | 0.366 ns |  2.43 |    0.01 | 0.0038 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 134.77 ns |  6.662 ns | 0.365 ns |  1.81 |    0.01 | 0.0031 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  45.61 ns |  1.745 ns | 0.096 ns |  0.61 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  53.70 ns |  2.161 ns | 0.118 ns |  0.72 |    0.00 | 0.0015 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           |  80.27 ns |  4.334 ns | 0.238 ns |  1.08 |    0.00 | 0.0038 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 450.59 ns | 10.143 ns | 0.556 ns |  6.05 |    0.02 | 0.0043 |     384 B |        1.71 |
