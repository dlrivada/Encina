```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.1 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8.591 μs |  6.5584 μs | 0.3595 μs |  1.00 |    0.00 |    5 | 0.0305 | 0.0153 |    4005 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8.493 μs |  3.5735 μs | 0.1959 μs |  0.99 |    0.04 |    5 | 0.0305 | 0.0153 |    3473 B |        0.87 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.731 μs |  1.1827 μs | 0.0648 μs |  0.32 |    0.01 |    3 | 0.0038 |      - |     512 B |        0.13 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.482 μs |  0.2292 μs | 0.0126 μs |  0.17 |    0.01 |    2 | 0.0038 |      - |     384 B |        0.10 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4.701 μs |  0.4886 μs | 0.0268 μs |  0.55 |    0.02 |    4 | 0.0076 |      - |    1048 B |        0.26 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.053 μs |  0.3632 μs | 0.0199 μs |  0.12 |    0.00 |    1 | 0.0095 |      - |     920 B |        0.23 |
| &#39;Risk assessment: 100-record dataset&#39;     | 294.890 μs | 96.6063 μs | 5.2953 μs | 34.36 |    1.36 |    6 | 3.4180 |      - |  288512 B |       72.04 |
