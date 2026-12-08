```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   9.663 μs |  5.7572 μs | 0.3156 μs |  1.00 |    0.00 |    5 | 0.0305 | 0.0153 |    3472 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   9.763 μs |  3.6007 μs | 0.1974 μs |  1.01 |    0.03 |    5 | 0.0458 | 0.0305 |    4742 B |        1.37 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.905 μs |  0.2697 μs | 0.0148 μs |  0.30 |    0.01 |    3 | 0.0038 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.567 μs |  0.3535 μs | 0.0194 μs |  0.16 |    0.00 |    2 | 0.0038 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   5.351 μs |  0.2683 μs | 0.0147 μs |  0.55 |    0.02 |    4 | 0.0076 |      - |    1048 B |        0.30 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.206 μs |  0.0932 μs | 0.0051 μs |  0.12 |    0.00 |    1 | 0.0095 |      - |     920 B |        0.26 |
| &#39;Risk assessment: 100-record dataset&#39;     | 312.391 μs | 26.9659 μs | 1.4781 μs | 32.35 |    0.93 |    6 | 3.4180 |      - |  288512 B |       83.10 |
