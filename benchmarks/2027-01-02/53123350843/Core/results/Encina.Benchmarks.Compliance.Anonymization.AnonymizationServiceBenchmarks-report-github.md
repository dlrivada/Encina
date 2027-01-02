```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |  10.553 μs |  6.6303 μs | 0.3634 μs |  1.00 |    0.00 |    5 |  0.1831 | 0.0916 |    3389 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |  10.452 μs |  3.2950 μs | 0.1806 μs |  0.99 |    0.03 |    5 |  0.1831 | 0.0916 |    3472 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   3.395 μs |  0.2359 μs | 0.0129 μs |  0.32 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.739 μs |  0.4644 μs | 0.0255 μs |  0.16 |    0.01 |    2 |  0.0229 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   6.080 μs |  0.9379 μs | 0.0514 μs |  0.58 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.355 μs |  0.0651 μs | 0.0036 μs |  0.13 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 325.677 μs | 18.8218 μs | 1.0317 μs | 30.88 |    0.94 |    6 | 17.0898 | 0.4883 |  288512 B |       85.13 |
