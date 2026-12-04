```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.31GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.97 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3.067 μs | 0.0516 μs | 0.0341 μs |  1.07 |    0.01 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 4.991 μs | 0.0503 μs | 0.0299 μs |  1.74 |    0.02 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 2.896 μs | 0.0230 μs | 0.0120 μs |  1.01 |    0.01 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3.030 μs | 0.0389 μs | 0.0257 μs |  1.06 |    0.01 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.083 μs | 0.0227 μs | 0.0150 μs |  0.73 |    0.01 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 4.662 μs | 0.1749 μs | 0.1157 μs |  1.63 |    0.04 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.863 μs | 0.0373 μs | 0.0246 μs |  1.00 |    0.00 | 0.0038 |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 3.053 μs | 0.5296 μs | 0.0290 μs |  1.07 |    0.02 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 5.053 μs | 0.3807 μs | 0.0209 μs |  1.77 |    0.04 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 2.835 μs | 0.2818 μs | 0.0154 μs |  1.00 |    0.02 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 2.961 μs | 0.3100 μs | 0.0170 μs |  1.04 |    0.02 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 2.083 μs | 0.2134 μs | 0.0117 μs |  0.73 |    0.02 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 4.631 μs | 1.1750 μs | 0.0644 μs |  1.63 |    0.04 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 2.850 μs | 1.2119 μs | 0.0664 μs |  1.00 |    0.00 | 0.0038 |     456 B |        1.00 |
