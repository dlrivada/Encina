```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.09 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method              | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------- |----------- |--------------- |------------ |----------:|-----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Email_Partial       | Job-YFEFPZ | 10             | Default     | 103.21 ns |   1.941 ns | 1.284 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | Job-YFEFPZ | 10             | Default     | 444.94 ns |   7.911 ns | 5.233 ns |  4.31 |    0.07 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | Job-YFEFPZ | 10             | Default     | 519.03 ns |   3.331 ns | 2.203 ns |  5.03 |    0.06 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | Job-YFEFPZ | 10             | Default     | 432.07 ns |   2.644 ns | 1.749 ns |  4.19 |    0.05 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | Job-YFEFPZ | 10             | Default     | 188.46 ns |   2.201 ns | 1.310 ns |  1.83 |    0.02 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | Job-YFEFPZ | 10             | Default     | 134.50 ns |   2.867 ns | 1.896 ns |  1.30 |    0.02 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | Job-YFEFPZ | 10             | Default     | 226.54 ns |   1.802 ns | 1.192 ns |  2.20 |    0.03 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | Job-YFEFPZ | 10             | Default     | 196.82 ns |   1.224 ns | 0.810 ns |  1.91 |    0.02 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | Job-YFEFPZ | 10             | Default     |  64.51 ns |   1.150 ns | 0.760 ns |  0.63 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Short         | Job-YFEFPZ | 10             | Default     |  83.93 ns |   1.321 ns | 0.874 ns |  0.81 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Long          | Job-YFEFPZ | 10             | Default     | 111.29 ns |   3.788 ns | 2.505 ns |  1.08 |    0.03 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | Job-YFEFPZ | 10             | Default     | 605.61 ns |   4.189 ns | 2.771 ns |  5.87 |    0.07 | 0.0229 |     384 B |        1.71 |
|                     |            |                |             |           |            |          |       |         |        |           |             |
| Email_Partial       | ShortRun   | 3              | 1           | 104.05 ns |   2.599 ns | 0.142 ns |  1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| Phone_Partial       | ShortRun   | 3              | 1           | 443.34 ns | 125.111 ns | 6.858 ns |  4.26 |    0.06 | 0.0310 |     520 B |        2.32 |
| CreditCard_Partial  | ShortRun   | 3              | 1           | 524.12 ns |  15.150 ns | 0.830 ns |  5.04 |    0.01 | 0.0324 |     544 B |        2.43 |
| SSN_Partial         | ShortRun   | 3              | 1           | 427.16 ns | 140.746 ns | 7.715 ns |  4.11 |    0.06 | 0.0310 |     520 B |        2.32 |
| Name_Partial        | ShortRun   | 3              | 1           | 189.75 ns |  36.239 ns | 1.986 ns |  1.82 |    0.02 | 0.0167 |     280 B |        1.25 |
| Address_Partial     | ShortRun   | 3              | 1           | 132.20 ns |  35.802 ns | 1.962 ns |  1.27 |    0.02 | 0.0196 |     328 B |        1.46 |
| DateOfBirth_Partial | ShortRun   | 3              | 1           | 229.87 ns |  18.165 ns | 0.996 ns |  2.21 |    0.01 | 0.0191 |     320 B |        1.43 |
| IPAddress_Partial   | ShortRun   | 3              | 1           | 188.06 ns |   1.502 ns | 0.082 ns |  1.81 |    0.00 | 0.0157 |     264 B |        1.18 |
| Custom_FullMasking  | ShortRun   | 3              | 1           |  65.50 ns |   7.617 ns | 0.418 ns |  0.63 |    0.00 | 0.0076 |     128 B |        0.57 |
| Email_Short         | ShortRun   | 3              | 1           |  77.11 ns |  16.559 ns | 0.908 ns |  0.74 |    0.01 | 0.0076 |     128 B |        0.57 |
| Email_Long          | ShortRun   | 3              | 1           | 107.13 ns |  51.542 ns | 2.825 ns |  1.03 |    0.02 | 0.0196 |     328 B |        1.46 |
| RegexPattern        | ShortRun   | 3              | 1           | 614.28 ns |  45.287 ns | 2.482 ns |  5.90 |    0.02 | 0.0229 |     384 B |        1.71 |
