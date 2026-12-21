```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   7,243.9 ns |  6,746.58 ns | 369.80 ns |  1.00 |    0.00 |    5 |  0.1678 | 0.0839 |    2808 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,199.9 ns |  2,664.21 ns | 146.03 ns |  1.00 |    0.05 |    5 |  0.1678 | 0.0839 |    2888 B |        1.03 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,107.9 ns |    196.22 ns |  10.76 ns |  0.29 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,030.5 ns |     96.51 ns |   5.29 ns |  0.14 |    0.01 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,584.5 ns |    125.14 ns |   6.86 ns |  0.50 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     695.2 ns |     75.59 ns |   4.14 ns |  0.10 |    0.00 |    1 |  0.0544 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 176,701.7 ns | 16,709.50 ns | 915.90 ns | 24.44 |    1.12 |    6 | 17.0898 | 0.4883 |  288512 B |      102.75 |
