```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   7,712.7 ns |  4,611.24 ns |   252.76 ns |  1.00 |    0.00 |    5 |  0.1678 | 0.0839 |    2808 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,200.5 ns |  1,045.95 ns |    57.33 ns |  0.93 |    0.03 |    5 |  0.2136 | 0.1221 |    4074 B |        1.45 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,164.7 ns |    292.74 ns |    16.05 ns |  0.28 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,108.6 ns |    749.12 ns |    41.06 ns |  0.14 |    0.01 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,822.5 ns |    891.98 ns |    48.89 ns |  0.50 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     732.3 ns |     33.40 ns |     1.83 ns |  0.10 |    0.00 |    1 |  0.0544 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 198,009.6 ns | 88,484.98 ns | 4,850.16 ns | 25.69 |    0.92 |    6 | 17.0898 | 0.4883 |  288512 B |      102.75 |
