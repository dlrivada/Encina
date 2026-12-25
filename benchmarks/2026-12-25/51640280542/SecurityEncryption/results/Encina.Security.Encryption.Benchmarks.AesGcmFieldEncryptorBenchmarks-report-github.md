```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 4.543 μs | 0.0191 μs | 0.0127 μs |  1.02 |    0.00 | 0.0153 |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 8.287 μs | 0.0451 μs | 0.0298 μs |  1.86 |    0.01 | 0.0153 |    1856 B |        1.77 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 4.391 μs | 0.0074 μs | 0.0049 μs |  0.99 |    0.00 | 0.0076 |    1048 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 4.586 μs | 0.0217 μs | 0.0144 μs |  1.03 |    0.00 | 0.0153 |    1768 B |        1.69 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 3.704 μs | 0.0093 μs | 0.0062 μs |  0.83 |    0.00 | 0.0076 |     912 B |        0.87 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 6.536 μs | 0.0287 μs | 0.0190 μs |  1.47 |    0.01 | 0.1526 |   13288 B |       12.68 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 4.444 μs | 0.0165 μs | 0.0098 μs |  1.00 |    0.00 | 0.0076 |    1048 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 4.559 μs | 0.0371 μs | 0.0020 μs |  1.03 |    0.00 | 0.0153 |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 8.268 μs | 2.1655 μs | 0.1187 μs |  1.88 |    0.02 | 0.0153 |    1856 B |        1.77 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 4.398 μs | 0.3244 μs | 0.0178 μs |  1.00 |    0.00 | 0.0076 |    1048 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 4.608 μs | 0.4104 μs | 0.0225 μs |  1.05 |    0.00 | 0.0153 |    1768 B |        1.69 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 3.738 μs | 0.2918 μs | 0.0160 μs |  0.85 |    0.00 | 0.0076 |     912 B |        0.87 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 6.501 μs | 0.4749 μs | 0.0260 μs |  1.47 |    0.01 | 0.1526 |   13288 B |       12.68 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 4.409 μs | 0.1561 μs | 0.0086 μs |  1.00 |    0.00 | 0.0076 |    1048 B |        1.00 |
