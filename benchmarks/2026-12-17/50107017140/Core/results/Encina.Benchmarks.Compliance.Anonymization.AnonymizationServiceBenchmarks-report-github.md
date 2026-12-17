```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  10.699 μs |  1.2675 μs | 0.0695 μs |  1.00 |    0.00 |    4 |  0.1831 | 0.0916 |    3398 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  10.581 μs |  2.5468 μs | 0.1396 μs |  0.99 |    0.01 |    4 |  0.1831 | 0.0916 |    3470 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.622 μs |  0.2513 μs | 0.0138 μs |  0.34 |    0.00 |    2 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.707 μs |  0.1388 μs | 0.0076 μs |  0.16 |    0.00 |    1 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   5.943 μs |  0.3277 μs | 0.0180 μs |  0.56 |    0.00 |    3 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.516 μs |  0.2367 μs | 0.0130 μs |  0.14 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 323.202 μs | 25.8112 μs | 1.4148 μs | 30.21 |    0.20 |    5 | 17.0898 | 0.4883 |  288512 B |       84.91 |
