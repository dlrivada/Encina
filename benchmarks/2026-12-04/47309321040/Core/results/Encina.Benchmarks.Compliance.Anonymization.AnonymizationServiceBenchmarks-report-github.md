```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.08 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   8,300.4 ns | 3,235.23 ns | 177.33 ns |  1.00 |    0.00 |    5 | 0.0381 | 0.0305 |    3480 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,528.7 ns | 4,321.01 ns | 236.85 ns |  0.91 |    0.03 |    5 | 0.0458 | 0.0305 |    4144 B |        1.19 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   1,909.9 ns |    54.53 ns |   2.99 ns |  0.23 |    0.00 |    3 | 0.0038 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,161.8 ns |    12.83 ns |   0.70 ns |  0.14 |    0.00 |    2 | 0.0038 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,452.0 ns |    81.54 ns |   4.47 ns |  0.42 |    0.01 |    4 | 0.0114 |      - |    1048 B |        0.30 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     897.8 ns |    49.50 ns |   2.71 ns |  0.11 |    0.00 |    1 | 0.0105 |      - |     920 B |        0.26 |
| &#39;Risk assessment: 100-record dataset&#39;     | 240,719.9 ns | 8,607.60 ns | 471.81 ns | 29.01 |    0.54 |    6 | 3.4180 |      - |  288512 B |       82.91 |
