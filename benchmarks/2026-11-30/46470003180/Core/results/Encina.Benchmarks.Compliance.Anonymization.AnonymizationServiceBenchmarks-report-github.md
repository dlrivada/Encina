```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.40GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   9,285.6 ns |  1,350.42 ns |    74.02 ns |  1.00 |    0.00 |    5 |  0.2289 | 0.0916 |    4097 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   9,459.1 ns |  4,566.09 ns |   250.28 ns |  1.02 |    0.02 |    5 |  0.1984 | 0.0610 |    3568 B |        0.87 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,354.6 ns |     35.10 ns |     1.92 ns |  0.25 |    0.00 |    3 |  0.0305 |      - |     512 B |        0.12 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,260.9 ns |    303.34 ns |    16.63 ns |  0.14 |    0.00 |    2 |  0.0229 |      - |     392 B |        0.10 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4,058.9 ns |    136.87 ns |     7.50 ns |  0.44 |    0.00 |    4 |  0.0610 |      - |    1048 B |        0.26 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     862.5 ns |    127.70 ns |     7.00 ns |  0.09 |    0.00 |    1 |  0.0553 |      - |     936 B |        0.23 |
| &#39;Risk assessment: 100-record dataset&#39;     | 208,110.3 ns | 53,296.37 ns | 2,921.35 ns | 22.41 |    0.31 |    6 | 17.3340 | 0.4883 |  291296 B |       71.10 |
