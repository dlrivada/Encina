```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   7,814.2 ns | 1,290.64 ns |  70.74 ns |  1.00 |    0.00 |    5 | 0.0305 | 0.0229 |    2808 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,353.8 ns | 3,302.93 ns | 181.04 ns |  0.94 |    0.02 |    5 | 0.0305 | 0.0153 |    3474 B |        1.24 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   1,882.7 ns |    93.55 ns |   5.13 ns |  0.24 |    0.00 |    3 | 0.0057 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,125.6 ns |    65.22 ns |   3.58 ns |  0.14 |    0.00 |    2 | 0.0038 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,375.9 ns |    90.31 ns |   4.95 ns |  0.43 |    0.00 |    4 | 0.0114 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     836.2 ns |    24.41 ns |   1.34 ns |  0.11 |    0.00 |    1 | 0.0105 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 238,058.3 ns |   665.85 ns |  36.50 ns | 30.47 |    0.24 |    6 | 3.4180 |      - |  288512 B |      102.75 |
