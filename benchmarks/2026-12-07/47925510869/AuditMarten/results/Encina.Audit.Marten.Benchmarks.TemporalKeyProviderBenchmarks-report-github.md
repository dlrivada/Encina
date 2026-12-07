```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   149.85 ns |    21.437 ns |  1.175 ns |  1.37 |    0.01 |    3 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    85.24 ns |     7.735 ns |  0.424 ns |  0.78 |    0.01 |    1 | 0.0062 |      - |     104 B |        0.31 |
| GetActiveKeysCount     | 12          | 2,180.71 ns |   327.855 ns | 17.971 ns | 19.88 |    0.22 |    4 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,919.69 ns | 1,386.893 ns | 76.020 ns | 26.62 |    0.64 |    5 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |   109.68 ns |    19.039 ns |  1.044 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
