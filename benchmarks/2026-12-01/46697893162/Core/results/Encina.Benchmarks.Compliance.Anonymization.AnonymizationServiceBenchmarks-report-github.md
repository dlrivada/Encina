```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.37 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   7,475.0 ns |  4,552.89 ns |   249.56 ns |  1.00 |    0.00 |    5 |  0.2289 | 0.0916 |    4067 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   7,796.2 ns |  3,601.03 ns |   197.38 ns |  1.04 |    0.04 |    5 |  0.1984 | 0.0610 |    3544 B |        0.87 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,253.9 ns |     78.77 ns |     4.32 ns |  0.30 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.13 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,153.6 ns |     49.56 ns |     2.72 ns |  0.15 |    0.00 |    2 |  0.0229 |      - |     384 B |        0.09 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   3,898.8 ns |    359.20 ns |    19.69 ns |  0.52 |    0.02 |    4 |  0.0610 |      - |    1048 B |        0.26 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     838.5 ns |    424.32 ns |    23.26 ns |  0.11 |    0.00 |    1 |  0.0544 |      - |     920 B |        0.23 |
| &#39;Risk assessment: 100-record dataset&#39;     | 192,586.1 ns | 27,111.52 ns | 1,486.07 ns | 25.78 |    0.77 |    6 | 17.0898 | 0.4883 |  288512 B |       70.94 |
