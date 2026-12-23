```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  11.016 μs |  9.6619 μs | 0.5296 μs |  1.00 |    0.00 |    5 |  0.1831 | 0.0916 |    3391 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  11.242 μs |  6.1298 μs | 0.3360 μs |  1.02 |    0.05 |    5 |  0.2136 | 0.1221 |    4069 B |        1.20 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.517 μs |  0.4736 μs | 0.0260 μs |  0.32 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.833 μs |  0.2584 μs | 0.0142 μs |  0.17 |    0.01 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.083 μs |  0.8809 μs | 0.0483 μs |  0.55 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.293 μs |  0.2358 μs | 0.0129 μs |  0.12 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 316.386 μs | 42.1805 μs | 2.3121 μs | 28.76 |    1.19 |    6 | 17.0898 | 0.4883 |  288512 B |       85.08 |
