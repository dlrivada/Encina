```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8.982 μs | 1.1725 μs | 0.0643 μs |  1.00 |    0.00 |    5 |  0.2441 | 0.0916 |    4667 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8.816 μs | 1.8172 μs | 0.0996 μs |  0.98 |    0.01 |    5 |  0.2289 | 0.0916 |    4144 B |        0.89 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.734 μs | 0.4623 μs | 0.0253 μs |  0.30 |    0.00 |    3 |  0.0305 |      - |     512 B |        0.11 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.443 μs | 0.1995 μs | 0.0109 μs |  0.16 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.08 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4.702 μs | 0.2672 μs | 0.0146 μs |  0.52 |    0.00 |    4 |  0.0610 |      - |    1048 B |        0.22 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.082 μs | 0.1380 μs | 0.0076 μs |  0.12 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.20 |
| &#39;Risk assessment: 100-record dataset&#39;     | 237.837 μs | 8.6336 μs | 0.4732 μs | 26.48 |    0.17 |    6 | 17.0898 | 0.4883 |  288512 B |       61.82 |
