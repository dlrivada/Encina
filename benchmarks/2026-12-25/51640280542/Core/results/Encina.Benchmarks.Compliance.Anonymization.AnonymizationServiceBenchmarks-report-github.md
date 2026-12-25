```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.39GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   9.237 μs |  4.8210 μs | 0.2643 μs |  1.00 |    0.00 |    5 |  0.1831 | 0.0916 |    3398 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   9.273 μs |  5.1178 μs | 0.2805 μs |  1.00 |    0.04 |    5 |  0.1678 | 0.0763 |    2872 B |        0.85 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.148 μs |  1.2248 μs | 0.0671 μs |  0.34 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.461 μs |  0.4033 μs | 0.0221 μs |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   5.112 μs |  2.0460 μs | 0.1121 μs |  0.55 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.093 μs |  0.2367 μs | 0.0130 μs |  0.12 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 256.078 μs | 86.0528 μs | 4.7168 μs | 27.74 |    0.82 |    6 | 17.0898 | 0.4883 |  288512 B |       84.91 |
