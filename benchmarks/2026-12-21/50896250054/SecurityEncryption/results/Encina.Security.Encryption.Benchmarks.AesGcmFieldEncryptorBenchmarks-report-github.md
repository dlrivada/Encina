```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3.270 μs | 0.0382 μs | 0.0253 μs |  1.15 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 4.789 μs | 0.0438 μs | 0.0290 μs |  1.69 |    0.01 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 2.847 μs | 0.0254 μs | 0.0151 μs |  1.00 |    0.01 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3.047 μs | 0.0202 μs | 0.0134 μs |  1.08 |    0.00 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 1.902 μs | 0.0092 μs | 0.0061 μs |  0.67 |    0.00 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 4.583 μs | 0.1138 μs | 0.0753 μs |  1.62 |    0.03 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.833 μs | 0.0082 μs | 0.0043 μs |  1.00 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 3.014 μs | 0.1239 μs | 0.0068 μs |  1.05 |    0.00 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 5.218 μs | 0.6260 μs | 0.0343 μs |  1.82 |    0.01 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 2.855 μs | 0.3297 μs | 0.0181 μs |  0.99 |    0.01 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 2.993 μs | 0.3697 μs | 0.0203 μs |  1.04 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 1.873 μs | 0.0973 μs | 0.0053 μs |  0.65 |    0.00 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 4.622 μs | 0.7759 μs | 0.0425 μs |  1.61 |    0.01 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 2.873 μs | 0.2534 μs | 0.0139 μs |  1.00 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
