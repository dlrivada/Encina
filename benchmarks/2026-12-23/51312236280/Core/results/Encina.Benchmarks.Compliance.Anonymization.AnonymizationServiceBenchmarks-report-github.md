```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   7,432.5 ns | 3,711.21 ns | 203.42 ns |  1.00 |    0.00 |    5 | 0.0305 | 0.0153 |    3392 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,115.2 ns | 4,633.81 ns | 253.99 ns |  0.96 |    0.04 |    5 | 0.0305 | 0.0229 |    2888 B |        0.85 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   1,884.8 ns |   110.09 ns |   6.03 ns |  0.25 |    0.01 |    3 | 0.0038 |      - |     512 B |        0.15 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,107.6 ns |    52.34 ns |   2.87 ns |  0.15 |    0.00 |    2 | 0.0038 |      - |     384 B |        0.11 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,360.4 ns |   139.86 ns |   7.67 ns |  0.45 |    0.01 |    4 | 0.0114 |      - |    1048 B |        0.31 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     834.7 ns |    31.32 ns |   1.72 ns |  0.11 |    0.00 |    1 | 0.0105 |      - |     920 B |        0.27 |
| &#39;Risk assessment: 100-record dataset&#39;     | 239,139.3 ns | 8,364.17 ns | 458.47 ns | 32.19 |    0.77 |    6 | 3.4180 |      - |  288512 B |       85.06 |
