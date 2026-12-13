```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.05 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | Mean         | Error       | StdDev      | Median       | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |-------------:|------------:|------------:|-------------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| &#39;Tokenize: UUID format&#39;                   |   9,412.0 ns |   316.28 ns |   453.60 ns |   9,273.8 ns |  1.00 |    0.00 |    5 |  0.1678 | 0.0763 |    2808 B |        1.00 |
| &#39;Tokenize: prefixed format&#39;               |   9,876.2 ns |   291.54 ns |   418.11 ns |   9,715.2 ns |  1.05 |    0.07 |    5 |  0.1678 | 0.0763 |    2888 B |        1.03 |
| &#39;Pseudonymize: AES-256-GCM&#39;               |   2,674.6 ns |    11.26 ns |    15.42 ns |   2,677.1 ns |  0.28 |    0.01 |    3 |  0.0305 |      - |     512 B |        0.18 |
| &#39;Pseudonymize: HMAC-SHA256&#39;               |   1,356.7 ns |    11.49 ns |    16.11 ns |   1,350.1 ns |  0.14 |    0.01 |    2 |  0.0229 |      - |     384 B |        0.14 |
| &#39;Pseudonymize + Depseudonymize roundtrip&#39; |   4,828.0 ns |   155.44 ns |   227.83 ns |   5,017.2 ns |  0.51 |    0.03 |    4 |  0.0610 |      - |    1048 B |        0.37 |
| &#39;Anonymize: data masking (2 fields)&#39;      |     950.1 ns |     4.11 ns |     6.15 ns |     949.7 ns |  0.10 |    0.00 |    1 |  0.0534 |      - |     920 B |        0.33 |
| &#39;Risk assessment: 100-record dataset&#39;     | 238,187.1 ns | 1,533.00 ns | 2,247.05 ns | 238,233.3 ns | 25.36 |    1.19 |    6 | 17.0898 | 0.4883 |  288512 B |      102.75 |
