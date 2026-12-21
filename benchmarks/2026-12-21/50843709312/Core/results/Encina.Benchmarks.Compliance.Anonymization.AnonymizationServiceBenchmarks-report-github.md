```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   9.637 μs |  4.1745 μs | 0.2288 μs |  1.00 |    0.00 |    5 | 0.0305 | 0.0153 |    2800 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   9.533 μs |  3.9791 μs | 0.2181 μs |  0.99 |    0.03 |    5 | 0.0305 | 0.0153 |    4073 B |        1.45 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2.969 μs |  4.0678 μs | 0.2230 μs |  0.31 |    0.02 |    3 | 0.0038 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1.571 μs |  0.1921 μs | 0.0105 μs |  0.16 |    0.00 |    2 | 0.0038 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   5.164 μs |  0.2144 μs | 0.0117 μs |  0.54 |    0.01 |    4 | 0.0076 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |   1.151 μs |  0.0187 μs | 0.0010 μs |  0.12 |    0.00 |    1 | 0.0095 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 315.232 μs | 51.5524 μs | 2.8258 μs | 32.72 |    0.72 |    6 | 3.4180 |      - |  288512 B |      103.04 |
