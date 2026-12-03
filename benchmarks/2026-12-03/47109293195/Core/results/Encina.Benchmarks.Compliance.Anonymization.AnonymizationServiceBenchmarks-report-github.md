```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.07 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,084.9 ns |  3,320.82 ns | 182.03 ns |  1.00 |    0.00 |    5 | 0.0381 | 0.0305 |    3480 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   8,260.2 ns |  2,436.37 ns | 133.55 ns |  1.02 |    0.02 |    5 | 0.0381 | 0.0305 |    3560 B |        1.02 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   1,893.0 ns |    168.06 ns |   9.21 ns |  0.23 |    0.00 |    3 | 0.0038 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,163.1 ns |    111.29 ns |   6.10 ns |  0.14 |    0.00 |    2 | 0.0038 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,445.9 ns |    101.74 ns |   5.58 ns |  0.43 |    0.01 |    4 | 0.0114 |      - |    1048 B |        0.30 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     893.4 ns |     38.63 ns |   2.12 ns |  0.11 |    0.00 |    1 | 0.0105 |      - |     920 B |        0.26 |
| &#39;Risk assessment: 100-record dataset&#39;     | 238,846.0 ns | 10,270.67 ns | 562.97 ns | 29.55 |    0.59 |    6 | 3.4180 |      - |  288512 B |       82.91 |
