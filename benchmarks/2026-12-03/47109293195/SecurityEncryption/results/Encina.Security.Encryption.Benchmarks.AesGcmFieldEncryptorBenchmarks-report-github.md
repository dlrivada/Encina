```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.1 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3.170 μs | 0.0243 μs | 0.0145 μs |  0.98 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 5.078 μs | 0.0384 μs | 0.0254 μs |  1.57 |    0.01 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 2.975 μs | 0.0236 μs | 0.0156 μs |  0.92 |    0.01 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3.103 μs | 0.0218 μs | 0.0130 μs |  0.96 |    0.00 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 1.985 μs | 0.0075 μs | 0.0039 μs |  0.61 |    0.00 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 5.270 μs | 0.0655 μs | 0.0433 μs |  1.63 |    0.01 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 3.228 μs | 0.0150 μs | 0.0099 μs |  1.00 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 3.273 μs | 1.5992 μs | 0.0877 μs |  1.08 |    0.03 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 5.034 μs | 0.3069 μs | 0.0168 μs |  1.66 |    0.01 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 2.971 μs | 0.1764 μs | 0.0097 μs |  0.98 |    0.01 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 3.383 μs | 0.1200 μs | 0.0066 μs |  1.12 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 1.999 μs | 0.0726 μs | 0.0040 μs |  0.66 |    0.01 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 5.072 μs | 0.6317 μs | 0.0346 μs |  1.68 |    0.02 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 3.027 μs | 0.5454 μs | 0.0299 μs |  1.00 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
