```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8.899 μs |  3.5609 μs | 0.1952 μs |  1.00 |    0.00 |    5 | 0.0305 | 0.0153 |    3399 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8.874 μs |  4.9366 μs | 0.2706 μs |  1.00 |    0.03 |    5 | 0.0305 | 0.0153 |    3460 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.688 μs |  0.4326 μs | 0.0237 μs |  0.30 |    0.01 |    3 | 0.0038 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.427 μs |  0.0579 μs | 0.0032 μs |  0.16 |    0.00 |    2 | 0.0038 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4.816 μs |  0.2347 μs | 0.0129 μs |  0.54 |    0.01 |    4 | 0.0076 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.042 μs |  0.0819 μs | 0.0045 μs |  0.12 |    0.00 |    1 | 0.0095 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 289.298 μs | 24.9152 μs | 1.3657 μs | 32.52 |    0.64 |    6 | 3.4180 |      - |  288512 B |       84.88 |
