```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error         | StdDev       | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|--------------:|-------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,737.6 ns |   4,578.48 ns |    250.96 ns |  1.00 |    0.00 |    5 | 0.0381 | 0.0305 |    3480 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8,717.4 ns |   6,445.47 ns |    353.30 ns |  1.00 |    0.04 |    5 | 0.0381 | 0.0305 |    3560 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   1,795.1 ns |      99.10 ns |      5.43 ns |  0.21 |    0.01 |    3 | 0.0057 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,105.7 ns |      52.30 ns |      2.87 ns |  0.13 |    0.00 |    2 | 0.0038 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,340.2 ns |     213.32 ns |     11.69 ns |  0.38 |    0.01 |    4 | 0.0114 |      - |    1048 B |        0.30 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     856.5 ns |      17.88 ns |      0.98 ns |  0.10 |    0.00 |    1 | 0.0105 |      - |     920 B |        0.26 |
| &#39;Risk assessment: 100-record dataset&#39;     | 258,170.1 ns | 278,012.56 ns | 15,238.81 ns | 29.56 |    1.68 |    6 | 3.4180 |      - |  288512 B |       82.91 |
