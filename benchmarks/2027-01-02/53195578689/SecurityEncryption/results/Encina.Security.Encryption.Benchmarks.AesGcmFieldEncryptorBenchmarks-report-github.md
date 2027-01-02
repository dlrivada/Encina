```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 4.507 μs | 0.0571 μs | 0.0378 μs |  1.04 |    0.01 | 0.0992 |      - |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 7.943 μs | 0.0802 μs | 0.0531 μs |  1.83 |    0.02 | 0.1068 |      - |    1856 B |        1.77 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 4.435 μs | 0.1381 μs | 0.0913 μs |  1.02 |    0.02 | 0.0610 |      - |    1048 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 4.483 μs | 0.0719 μs | 0.0475 μs |  1.03 |    0.01 | 0.0992 |      - |    1768 B |        1.69 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 3.496 μs | 0.0598 μs | 0.0356 μs |  0.81 |    0.01 | 0.0534 |      - |     912 B |        0.87 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 5.292 μs | 0.0429 μs | 0.0283 μs |  1.22 |    0.01 | 0.7935 | 0.0229 |   13288 B |       12.68 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 4.340 μs | 0.0586 μs | 0.0388 μs |  1.00 |    0.00 | 0.0610 |      - |    1048 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 4.514 μs | 1.1879 μs | 0.0651 μs |  1.03 |    0.02 | 0.0992 |      - |    1768 B |        1.69 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 7.926 μs | 0.5971 μs | 0.0327 μs |  1.82 |    0.02 | 0.1068 |      - |    1856 B |        1.77 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 4.325 μs | 0.8276 μs | 0.0454 μs |  0.99 |    0.01 | 0.0610 |      - |    1048 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 4.444 μs | 0.4577 μs | 0.0251 μs |  1.02 |    0.01 | 0.0992 |      - |    1768 B |        1.69 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 3.532 μs | 1.1923 μs | 0.0654 μs |  0.81 |    0.02 | 0.0534 |      - |     912 B |        0.87 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 5.206 μs | 1.8001 μs | 0.0987 μs |  1.19 |    0.02 | 0.7935 | 0.0229 |   13288 B |       12.68 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 4.366 μs | 0.9467 μs | 0.0519 μs |  1.00 |    0.00 | 0.0610 |      - |    1048 B |        1.00 |
