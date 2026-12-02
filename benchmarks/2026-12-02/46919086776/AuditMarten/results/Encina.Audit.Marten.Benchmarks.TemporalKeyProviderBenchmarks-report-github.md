```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.68 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |   130.49 ns |  23.804 ns |  1.305 ns |  1.24 |    0.02 |    3 | 0.0186 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    80.68 ns |   5.943 ns |  0.326 ns |  0.76 |    0.01 |    1 | 0.0062 |      - |     104 B |        0.31 |
| GetActiveKeysCount     | 12          | 2,063.60 ns | 357.269 ns | 19.583 ns | 19.53 |    0.25 |    4 | 0.1450 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,720.38 ns | 794.024 ns | 43.523 ns | 25.75 |    0.43 |    5 | 0.0496 | 0.0458 |     832 B |        2.48 |
| GetExistingKey         | 12          |   105.66 ns |  21.380 ns |  1.172 ns |  1.00 |    0.00 |    2 | 0.0200 |      - |     336 B |        1.00 |
