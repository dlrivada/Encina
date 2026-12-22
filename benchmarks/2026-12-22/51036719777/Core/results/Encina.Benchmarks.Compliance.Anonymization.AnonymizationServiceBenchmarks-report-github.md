```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   9.878 μs |  5.0092 μs | 0.2746 μs |  1.00 |    0.00 |    5 | 0.0305 | 0.0153 |    2800 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   9.807 μs |  2.0260 μs | 0.1111 μs |  0.99 |    0.03 |    5 | 0.0305 | 0.0153 |    2872 B |        1.03 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.746 μs |  0.5384 μs | 0.0295 μs |  0.28 |    0.01 |    3 | 0.0038 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.527 μs |  0.1750 μs | 0.0096 μs |  0.15 |    0.00 |    2 | 0.0038 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   5.023 μs |  0.4276 μs | 0.0234 μs |  0.51 |    0.01 |    4 | 0.0076 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.121 μs |  0.2033 μs | 0.0111 μs |  0.11 |    0.00 |    1 | 0.0095 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 317.263 μs | 31.1978 μs | 1.7101 μs | 32.13 |    0.80 |    6 | 3.4180 |      - |  288512 B |      103.04 |
